using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SiberVarlik.UI.Helpers;

/// <summary>
/// Yüksek DPI uyumlu, anti-aliased vektörel kalkan ve ağ düğümü amblemi üretir.
/// Hem kenar çubuğu logosu hem de pencere/görev çubuğu ikonu olarak kullanılır.
/// </summary>
public static class LogoUretici
{
    public static Bitmap LogoBitmapOlustur(int boyut = 48)
    {
        var bmp = new Bitmap(boyut, boyut, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        float s = boyut / 64f;

        // Dış kalkan yolu (sade, modern kurumsal mavi)
        using var kalkanYolu = new GraphicsPath();
        kalkanYolu.AddLine(32 * s, 4 * s, 56 * s, 13 * s);
        kalkanYolu.AddLine(56 * s, 13 * s, 56 * s, 30 * s);
        kalkanYolu.AddBezier(56 * s, 44 * s, 47 * s, 54 * s, 32 * s, 60 * s, 32 * s, 60 * s);
        kalkanYolu.AddBezier(32 * s, 60 * s, 17 * s, 54 * s, 8 * s, 44 * s, 8 * s, 30 * s);
        kalkanYolu.AddLine(8 * s, 30 * s, 8 * s, 13 * s);
        kalkanYolu.CloseFigure();

        using var dolgu = new SolidBrush(Color.FromArgb(30, 64, 175));
        g.FillPath(dolgu, kalkanYolu);

        // İnce iç kenar vurgusu
        using var icKalkan = new GraphicsPath();
        icKalkan.AddLine(32 * s, 9 * s, 51 * s, 16.5f * s);
        icKalkan.AddLine(51 * s, 16.5f * s, 51 * s, 30 * s);
        icKalkan.AddBezier(51 * s, 41 * s, 44 * s, 49.5f * s, 32 * s, 54.5f * s, 32 * s, 54.5f * s);
        icKalkan.AddBezier(32 * s, 54.5f * s, 20 * s, 49.5f * s, 13 * s, 41 * s, 13 * s, 30 * s);
        icKalkan.AddLine(13 * s, 30 * s, 13 * s, 16.5f * s);
        icKalkan.CloseFigure();

        using var kenarKalem = new Pen(Color.FromArgb(147, 197, 253), Math.Max(1.2f, 1.8f * s));
        g.DrawPath(kenarKalem, icKalkan);

        // Merkez siber düğüm ve güvenlik onay çizgisi (temiz beyaz)
        using var beyazKalem = new Pen(Color.White, Math.Max(2f, 3.6f * s))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(beyazKalem, new[]
        {
            new PointF(21 * s, 32 * s),
            new PointF(29 * s, 40 * s),
            new PointF(44 * s, 24 * s)
        });

        // Üst küçük tarama/düğüm noktası
        using var noktaFirca = new SolidBrush(Color.FromArgb(191, 219, 254));
        g.FillEllipse(noktaFirca, 29.5f * s, 13.5f * s, 5 * s, 5 * s);

        return bmp;
    }

    public static Icon UygulamaIkonuOlustur()
    {
        using var bmp = LogoBitmapOlustur(64);
        IntPtr hIcon = bmp.GetHicon();
        using var gecici = Icon.FromHandle(hIcon);
        var kopya = (Icon)gecici.Clone();
        DestroyIcon(hIcon);
        return kopya;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);
}
