using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SiberVarlik.UI.Helpers;

/// <summary>
/// Sol gezinme menüsü için temiz, minimalist, yüksek DPI uyumlu vektörel (18x18) ikonlar üretir.
/// Hem açık hem koyu WXI temalarında dengeli kontrast sunar.
/// </summary>
public static class IkonUretici
{
    private static readonly Color VarsayilanRenk = Color.FromArgb(59, 130, 246);

    public static Bitmap MenuIkonuOlustur(string tur, int boyut = 18)
    {
        var bmp = new Bitmap(boyut, boyut, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        float s = boyut / 20f;
        using var pen = new Pen(VarsayilanRenk, Math.Max(1.4f, 1.75f * s))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new SolidBrush(VarsayilanRenk);

        switch (tur)
        {
            case "Dashboard":
                g.DrawRectangle(pen, 2.5f * s, 2.5f * s, 6f * s, 6f * s);
                g.DrawRectangle(pen, 11.5f * s, 2.5f * s, 6f * s, 6f * s);
                g.DrawRectangle(pen, 2.5f * s, 11.5f * s, 6f * s, 6f * s);
                g.DrawRectangle(pen, 11.5f * s, 11.5f * s, 6f * s, 6f * s);
                break;

            case "Varliklar":
                g.DrawRectangle(pen, 2.5f * s, 3f * s, 15f * s, 5f * s);
                g.DrawRectangle(pen, 2.5f * s, 12f * s, 15f * s, 5f * s);
                g.FillEllipse(brush, 13.5f * s, 4.7f * s, 1.8f * s, 1.8f * s);
                g.FillEllipse(brush, 13.5f * s, 13.7f * s, 1.8f * s, 1.8f * s);
                break;

            case "Zafiyetler":
                using (var path = new GraphicsPath())
                {
                    path.AddLine(10 * s, 2 * s, 17 * s, 5 * s);
                    path.AddLine(17 * s, 5 * s, 17 * s, 10.5f * s);
                    path.AddBezier(17 * s, 14.5f * s, 14 * s, 17 * s, 10 * s, 18.2f * s, 10 * s, 18.2f * s);
                    path.AddBezier(10 * s, 18.2f * s, 6 * s, 17 * s, 3 * s, 14.5f * s, 3 * s, 10.5f * s);
                    path.AddLine(3 * s, 10.5f * s, 3 * s, 5 * s);
                    path.CloseFigure();
                    g.DrawPath(pen, path);
                }
                g.DrawLine(pen, 10 * s, 6.8f * s, 10 * s, 11.2f * s);
                g.FillEllipse(brush, 9.1f * s, 13.2f * s, 1.8f * s, 1.8f * s);
                break;

            case "Ekip":
                g.DrawEllipse(pen, 6.8f * s, 2.8f * s, 6.4f * s, 6.4f * s);
                g.DrawArc(pen, 3f * s, 11f * s, 14f * s, 10f * s, 180, 180);
                break;

            case "YapayZeka":
                using (var star = new GraphicsPath())
                {
                    star.AddLines(new[]
                    {
                        new PointF(10 * s, 2 * s),
                        new PointF(12.2f * s, 7.8f * s),
                        new PointF(18 * s, 10 * s),
                        new PointF(12.2f * s, 12.2f * s),
                        new PointF(10 * s, 18 * s),
                        new PointF(7.8f * s, 12.2f * s),
                        new PointF(2 * s, 10 * s),
                        new PointF(7.8f * s, 7.8f * s)
                    });
                    star.CloseFigure();
                    g.DrawPath(pen, star);
                }
                break;

            case "Raporlar":
                g.DrawRectangle(pen, 4f * s, 2.5f * s, 12f * s, 15f * s);
                g.DrawLine(pen, 7f * s, 7f * s, 13f * s, 7f * s);
                g.DrawLine(pen, 7f * s, 10.5f * s, 13f * s, 10.5f * s);
                g.DrawLine(pen, 7f * s, 14f * s, 11f * s, 14f * s);
                break;

            default: // Ayarlar
                g.DrawLine(pen, 3 * s, 6 * s, 17 * s, 6 * s);
                g.DrawLine(pen, 3 * s, 10 * s, 17 * s, 10 * s);
                g.DrawLine(pen, 3 * s, 14 * s, 17 * s, 14 * s);
                g.FillEllipse(brush, 6 * s, 4.3f * s, 3.4f * s, 3.4f * s);
                g.FillEllipse(brush, 11.5f * s, 8.3f * s, 3.4f * s, 3.4f * s);
                g.FillEllipse(brush, 7.5f * s, 12.3f * s, 3.4f * s, 3.4f * s);
                break;
        }

        return bmp;
    }
}
