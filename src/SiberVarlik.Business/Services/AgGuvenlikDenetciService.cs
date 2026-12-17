using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using SiberVarlik.Core.DTOs;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Enums;
using SiberVarlik.Core.Interfaces;

namespace SiberVarlik.Business.Services;

/// <summary>
/// Kayıtlı siber varlıklar için çoklu kritik TCP port denetimi ve canlı TLS/SSL sertifika
/// güvenlik yüzeyi analizi yapan servis.
/// </summary>
public class AgGuvenlikDenetciService : IAgGuvenlikDenetciServisi
{
    private static readonly (int Port, string Servis, bool Riskli, string Not)[] StandartPortlar =
    [
        (21, "FTP", true, "Şifresiz dosya aktarımı (SFTP/FTPS önerilir)"),
        (22, "SSH", false, "Anahtar tabanlı kimlik doğrulama zorunlu tutulmalı"),
        (23, "Telnet", true, "Şifresiz uzaktan erişim — derhal kapatılmalı"),
        (80, "HTTP", true, "Şifresiz web trafiği (HTTPS yönlendirmesi zorunlu olmalı)"),
        (443, "HTTPS", false, "TLS 1.2/1.3 ve güncel sertifika doğrulanmalı"),
        (445, "SMB", true, "Ağ paylaşımı — dış ağa kesinlikle kapalı olmalı"),
        (1433, "MSSQL", true, "Veritabanı portu — yalnızca uygulama VLAN'ına açık olmalı"),
        (3306, "MySQL", true, "Veritabanı portu — iç ağ kısıtlaması gerekli"),
        (3389, "RDP", true, "Uzak masaüstü — VPN/MFA arkasında tutulmalı"),
        (5432, "PostgreSQL", true, "Veritabanı portu — zorunlu SSL ve IP beyaz listesi gerekli"),
        (6379, "Redis", true, "Önbellek servisi — kimlik doğrulamasız dış erişime kapalı olmalı"),
        (8080, "HTTP-Alt", false, "Alternatif uygulama/proxy portu")
    ];

    private readonly IVarlikService _varlikService;
    private readonly IDenetimService _denetimService;

    public AgGuvenlikDenetciService(IVarlikService varlikService, IDenetimService denetimService)
    {
        _varlikService = varlikService;
        _denetimService = denetimService;
    }

    public async Task<YuzeyTaramaSonucDto> GuvenlikYuzeyiTaraAsync(int varlikId, int timeoutMs = 900)
    {
        var varlik = _varlikService.VarlikGetir(varlikId);
        int sinirliTimeout = Math.Clamp(timeoutMs, 250, 3000);

        var sonuc = new YuzeyTaramaSonucDto
        {
            VarlikId = varlik.Id,
            VarlikAdi = varlik.Ad,
            IpAdresi = varlik.IpAdresi,
            TaramaZamani = DateTime.Now
        };

        // 1. ICMP Ping Kontrolü
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(varlik.IpAdresi, sinirliTimeout);
            if (reply.Status == IPStatus.Success)
            {
                sonuc.PingBasariliMi = true;
                sonuc.PingGecikmeMs = reply.RoundtripTime;
            }
        }
        catch
        {
            sonuc.PingBasariliMi = false;
        }

        // 2. Paralel Çoklu Port Taraması
        var taranacaklar = StandartPortlar.ToList();
        int varsayilanPort = varlik.VarsayilanTaramaPortuGetir();
        if (varsayilanPort > 0 && !taranacaklar.Any(p => p.Port == varsayilanPort))
            taranacaklar.Add((varsayilanPort, "Varsayılan Servis", false, "Varlığa özel tanımlı port"));

        var portGorevleri = taranacaklar.Select(p => PortKontrolEtAsync(varlik.IpAdresi, p.Port, p.Servis, p.Riskli, p.Not, sinirliTimeout));
        sonuc.PortSonuclari = (await Task.WhenAll(portGorevleri)).OrderBy(p => p.Port).ToList();

        foreach (var acikRiskli in sonuc.PortSonuclari.Where(p => p.AcikMi && p.RiskliPortMu))
        {
            sonuc.GuvenlikBulgulari.Add($"Açık riskli port: TCP/{acikRiskli.Port} ({acikRiskli.ServisAdi}) — {acikRiskli.GuvenlikNotu}");
        }

        // 3. Canlı TLS/SSL Sertifika Kontrolü (WebUygulama HTTPS veya 443 açıksa)
        string? tlsHost = null;
        int tlsPort = 443;
        if (varlik is WebUygulamaVarlik web && Uri.TryCreate(web.Url, UriKind.Absolute, out var uri))
        {
            if (uri.Scheme == Uri.UriSchemeHttps)
            {
                tlsHost = uri.Host;
                tlsPort = uri.Port;
            }
            else
            {
                sonuc.GuvenlikBulgulari.Add($"Web uygulaması şifresiz HTTP üzerinden yayın yapıyor ({web.Url}). HTTPS zorunlu kılınmalıdır.");
            }
        }
        else if (sonuc.PortSonuclari.Any(p => p.Port == 443 && p.AcikMi))
        {
            tlsHost = varlik.IpAdresi;
            tlsPort = 443;
        }

        if (!string.IsNullOrWhiteSpace(tlsHost))
        {
            sonuc.TlsBilgisi = await TlsSertifikaDenetleAsync(tlsHost, tlsPort, Math.Max(sinirliTimeout, 2000));
            if (sonuc.TlsBilgisi.ZayifVeyaSuresiYaklasanMi)
                sonuc.GuvenlikBulgulari.Add($"TLS/Sertifika Uyarısı: {sonuc.TlsBilgisi.DurumMesaji}");
        }

        int acikPortSayisi = sonuc.PortSonuclari.Count(p => p.AcikMi);
        _denetimService.KayitEkle(
            DenetimOlayTipi.SaglikKontrolu,
            "GuvenlikYuzeyi",
            varlik.Id,
            $"{varlik.Ad} ({varlik.IpAdresi}) yüzey denetimi: {acikPortSayisi} açık port, {sonuc.GuvenlikBulgulari.Count} bulgu.");

        return sonuc;
    }

    private static async Task<PortDurumDto> PortKontrolEtAsync(
        string ip,
        int port,
        string servis,
        bool riskli,
        string not,
        int timeoutMs)
    {
        bool acik = false;
        try
        {
            using var tcp = new TcpClient();
            using var cts = new CancellationTokenSource(timeoutMs);
            await tcp.ConnectAsync(ip, port, cts.Token);
            acik = tcp.Connected;
        }
        catch
        {
            acik = false;
        }

        return new PortDurumDto
        {
            Port = port,
            ServisAdi = servis,
            AcikMi = acik,
            RiskliPortMu = riskli,
            GuvenlikNotu = acik ? not : "Kapalı / Filtrelenmiş"
        };
    }

    private static async Task<TlsSertifikaBilgiDto> TlsSertifikaDenetleAsync(string host, int port, int timeoutMs)
    {
        var bilgi = new TlsSertifikaBilgiDto
        {
            KontrolEdildiMi = true,
            HedefHost = $"{host}:{port}"
        };

        try
        {
            using var tcp = new TcpClient();
            using var cts = new CancellationTokenSource(timeoutMs);
            await tcp.ConnectAsync(host, port, cts.Token);

            SslPolicyErrors politikaHatasi = SslPolicyErrors.None;
            using var ssl = new SslStream(tcp.GetStream(), false, (_, _, _, errors) =>
            {
                politikaHatasi = errors;
                return true; // Sertifika metadata'sını inceleyebilmek için handshake'i tamamla ve hatayı raporla
            });

            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
            {
                TargetHost = host
            }, cts.Token);

            bilgi.BasariliMi = true;
            bilgi.Protokol = ssl.SslProtocol.ToString();

            if (ssl.RemoteCertificate != null)
            {
                using var cert = new X509Certificate2(ssl.RemoteCertificate);
                bilgi.Konu = cert.Subject;
                bilgi.Yayinci = cert.Issuer;
                bilgi.BitisTarihi = cert.NotAfter;
                bilgi.KalanGun = (int)Math.Floor((cert.NotAfter - DateTime.Now).TotalDays);

                bool zayifProtokol = ssl.SslProtocol != SslProtocols.Tls12 && ssl.SslProtocol != SslProtocols.Tls13;
                bool sureRiskli = bilgi.KalanGun <= 30;
                bool zincirHatali = politikaHatasi != SslPolicyErrors.None;

                bilgi.ZayifVeyaSuresiYaklasanMi = zayifProtokol || sureRiskli || zincirHatali;

                if (bilgi.KalanGun < 0)
                    bilgi.DurumMesaji = $"Sertifika süresi dolmuş! ({cert.NotAfter:dd.MM.yyyy})";
                else if (sureRiskli)
                    bilgi.DurumMesaji = $"Sertifika süresi yaklaşıyor: {bilgi.KalanGun} gün kaldı ({cert.NotAfter:dd.MM.yyyy}).";
                else if (zayifProtokol)
                    bilgi.DurumMesaji = $"Eski TLS protokolü ({bilgi.Protokol}) tespit edildi; TLS 1.2/1.3 önerilir.";
                else if (zincirHatali)
                    bilgi.DurumMesaji = $"Sertifika güven zinciri/isim doğrulama uyarısı ({politikaHatasi}), kalan: {bilgi.KalanGun} gün.";
                else
                    bilgi.DurumMesaji = $"Geçerli sertifika ({bilgi.Protokol}) — {bilgi.KalanGun} gün kaldı ({cert.NotAfter:dd.MM.yyyy}).";
            }
        }
        catch (Exception ex)
        {
            bilgi.BasariliMi = false;
            bilgi.DurumMesaji = $"TLS el sıkışması tamamlanamadı: {ex.Message}";
        }

        return bilgi;
    }
}
