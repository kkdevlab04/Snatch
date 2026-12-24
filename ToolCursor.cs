using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snatch;

/// <summary>도구별 마우스 포인터. 도구 아이콘을 32px 커서(.cur)로 만들어 쓰고, 한 번 만든 것은 캐시한다.</summary>
public static class ToolCursor
{
    private static readonly Dictionary<string, Cursor> _cache = new();

    private static readonly Dictionary<string, string> IconOf = new()
    {
        ["spot"] = "spot", ["arrow"] = "arrow", ["rect"] = "rect", ["ellipse"] = "ellipse", ["pen"] = "pen",
        ["blur"] = "blur", ["text"] = "text", ["callout"] = "callout", ["num"] = "num",
    };

    public static Cursor For(string tool)
    {
        if (tool == "select") return Cursors.Arrow;
        if (_cache.TryGetValue(tool, out var c)) return c;
        try { c = new Cursor(new MemoryStream(CurBytes(Pixels(tool), 2, 2))); }
        catch { c = Cursors.Cross; }   // 실패하면 기본 십자
        _cache[tool] = c;
        return c;
    }

    /// <summary>32×32 BGRA 픽셀 (위→아래 순서). 기본 화살표 + 오른쪽 아래 작은 도구 아이콘.</summary>
    private static byte[] Pixels(string tool)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            // 기본 포인터 모양 (화살표 끝 = 핫스팟 (2,2)) — 흰 채움, 검은 테두리
            var arrow = new StreamGeometry();
            using (var g = arrow.Open())
            {
                g.BeginFigure(new Point(2, 2), true, true);
                g.LineTo(new Point(2, 20), true, false);
                g.LineTo(new Point(7, 15.5), true, false);
                g.LineTo(new Point(10.5, 23), true, false);
                g.LineTo(new Point(13.5, 21.5), true, false);
                g.LineTo(new Point(10, 14.5), true, false);
                g.LineTo(new Point(16, 14.5), true, false);
            }
            dc.DrawGeometry(Brushes.White, new System.Windows.Media.Pen(Brushes.Black, 1.2), arrow);

            // 옆에 붙는 작은 도구 아이콘만 (오른쪽 아래, 13px, 배경 없음)
            const double ix = 16, iy = 16, isz = 16;
            if (IconOf.TryGetValue(tool, out var name))
            {
                var img = new BitmapImage(new Uri($"pack://application:,,,/icons/{name}.png"));
                dc.DrawImage(img, new Rect(ix + 2, iy + 2, isz - 4, isz - 4));
            }
            else
            {
                var p = new System.Windows.Media.Pen(Brushes.White, 1.5);
                if (tool == "xmark")
                {
                    dc.DrawLine(p, new Point(ix + 3, iy + 3), new Point(ix + isz - 3, iy + isz - 3));
                    dc.DrawLine(p, new Point(ix + isz - 3, iy + 3), new Point(ix + 3, iy + isz - 3));
                }
                else   // crop (자르기): 직각 모서리 두 개
                {
                    dc.DrawLine(p, new Point(ix + 4, iy + 2), new Point(ix + 4, iy + isz - 4));
                    dc.DrawLine(p, new Point(ix + 4, iy + isz - 4), new Point(ix + isz - 2, iy + isz - 4));
                    dc.DrawLine(p, new Point(ix + 2, iy + 4), new Point(ix + isz - 4, iy + 4));
                    dc.DrawLine(p, new Point(ix + isz - 4, iy + 4), new Point(ix + isz - 4, iy + isz - 2));
                }
            }
        }
        var rtb = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var bgra = new FormatConvertedBitmap(rtb, PixelFormats.Bgra32, null, 0);
        var buf = new byte[32 * 32 * 4];
        bgra.CopyPixels(buf, 32 * 4, 0);
        return buf;
    }

    /// <summary>CUR 파일 바이트: 아이콘 디렉터리 1개 + 32bpp DIB + 빈 AND 마스크(알파로 투명 처리).</summary>
    private static byte[] CurBytes(byte[] bgra, int hotX, int hotY)
    {
        const int S = 32;
        int xorSize = S * S * 4, andSize = (S / 8) * S;
        int dibSize = 40 + xorSize + andSize;
        var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            // ICONDIR
            w.Write((ushort)0); w.Write((ushort)2); w.Write((ushort)1);
            // ICONDIRENTRY (커서는 planes·bitcount 자리에 핫스팟)
            w.Write((byte)S); w.Write((byte)S); w.Write((byte)0); w.Write((byte)0);
            w.Write((ushort)hotX); w.Write((ushort)hotY);
            w.Write((uint)dibSize); w.Write((uint)22);
            // BITMAPINFOHEADER (높이 = XOR + AND)
            w.Write(40); w.Write(S); w.Write(S * 2); w.Write((ushort)1); w.Write((ushort)32);
            w.Write(0); w.Write(xorSize + andSize); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            // XOR 픽셀: 아래→위 순서
            for (int y = S - 1; y >= 0; y--) w.Write(bgra, y * S * 4, S * 4);
            // AND 마스크: 전부 0 → 알파값을 그대로 씀
            w.Write(new byte[andSize]);
        }
        return ms.ToArray();
    }
}
