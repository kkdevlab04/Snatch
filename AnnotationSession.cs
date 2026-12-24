using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Snatch;

/// <summary>
/// 주석 편집 기록 → 에이전트 전달 번들 (hex 구조).
/// 첫 도형을 그린 순간이 0초. 완료 시 표시별 키프레임과 필요한 영역 크롭을 저장하고 zip으로 묶음.
/// 좌표는 원본 이미지 픽셀 기준(자르기 무시).
/// </summary>
public sealed class AnnotationSession
{
    private const long MarkGapMs = 1500;   // 이 간격 안에 이어진 획은 같은 표시로 묶음
    private const double MarkNearPx = 24;  // 묶음 판정 여유 (원본 px)
    private const double CropPadPx = 40;   // 크롭 여백 (원본 px)

    private sealed class Stroke
    {
        public required string Tool;
        public long T0, T1;
        public required Rect Box;                       // 원본 px
        public required List<double> Pts;               // x, y, 경과 ms 세 개씩 (원본 px)
        public bool Active = true;                      // 실행 취소되면 false
    }

    private sealed record Snap(BitmapSource Img, Point Origin);   // Origin: 화면 캡처 왼쪽 위 (원본 px)

    private sealed class Mark
    {
        public readonly List<int> Strokes = new();
        public long T0, T1;
        public Rect Box;
        public Snap? Snap;                              // 이 표시의 마지막 활성 상태
    }

    private System.Diagnostics.Stopwatch? _clock;      // 첫 도형을 그릴 때 시작
    private readonly List<Stroke> _strokes = new();
    private readonly List<Mark> _marks = new();

    public void Start() => _clock ??= System.Diagnostics.Stopwatch.StartNew();
    public bool Started => _clock != null;
    public long Now => _clock?.ElapsedMilliseconds ?? 0;
    public bool HasActive => _strokes.Any(s => s.Active);

    /// <summary>커밋된 주석 한 건 추가. 반환값은 획 번호(실행 취소 연결용).</summary>
    public int Add(string tool, long t0, long t1, Rect box, List<(Point p, long t)> pts, BitmapSource img, Point origin)
    {
        var list = new List<double>();
        foreach (var (p, t) in pts) { list.Add(Math.Round(p.X, 1)); list.Add(Math.Round(p.Y, 1)); list.Add(t - t0); }
        _strokes.Add(new Stroke { Tool = tool, T0 = t0, T1 = t1, Box = box, Pts = list });
        int si = _strokes.Count - 1;
        var snap = new Snap(img, origin);

        var last = _marks.Count > 0 ? _marks[^1] : null;
        var near = last?.Box ?? Rect.Empty;
        if (last != null && !near.IsEmpty) near.Inflate(MarkNearPx, MarkNearPx);
        if (last != null && t0 - last.T1 <= MarkGapMs && !near.IsEmpty && near.IntersectsWith(box))
        {
            last.Strokes.Add(si); last.T1 = t1; last.Box = Rect.Union(last.Box, box); last.Snap = snap;
        }
        else
        {
            var m = new Mark { T0 = t0, T1 = t1, Box = box, Snap = snap };
            m.Strokes.Add(si);
            _marks.Add(m);
        }
        return si;
    }

    /// <summary>실행 취소·다시 실행. img·origin은 바뀐 뒤 화면 상태.</summary>
    public void SetActive(int si, bool active, BitmapSource img, Point origin)
    {
        _strokes[si].Active = active;
        var m = _marks.FirstOrDefault(mk => mk.Strokes.Contains(si));
        if (m != null && m.Strokes.Any(i => _strokes[i].Active)) m.Snap = new Snap(img, origin);
    }

    /// <summary>번들 폴더와 zip 생성. zip 경로 반환.</summary>
    public string Export(string folder, BitmapSource baseImg, BitmapSource finalImg, int origW, int origH)
    {
        // 활성 획만 번호를 새로 매김
        var map = new Dictionary<int, int>();
        var strokes = new List<object>();
        for (int i = 0; i < _strokes.Count; i++)
        {
            var s = _strokes[i];
            if (!s.Active) continue;
            map[i] = strokes.Count;
            strokes.Add(new { index = strokes.Count + 1, tool = s.Tool, t0 = s.T0, t1 = s.T1, fw = origW, fh = origH, pts = s.Pts });
        }
        var marks = _marks.Where(m => m.Strokes.Any(i => _strokes[i].Active)).ToList();
        Directory.CreateDirectory(Path.Combine(folder, "frames"));
        Directory.CreateDirectory(Path.Combine(folder, "crops"));

        SavePng(baseImg, Path.Combine(folder, "00_base.png"));
        SavePng(finalImg, Path.Combine(folder, "final_annotated.png"));

        var keyframes = new List<object>();
        var markJson = new List<object>();
        var cropFiles = new List<(BitmapSource img, string label)>();
        for (int mi = 0; mi < marks.Count; mi++)
        {
            var m = marks[mi];
            var idx = m.Strokes.Where(i => _strokes[i].Active).Select(i => map[i]).ToList();
            string frame = $"frames/frame-{mi + 1:00}.png", crop = $"crops/crop-{mi + 1:00}.png";
            string desc = Describe(m, origW, origH);
            if (m.Snap != null)
            {
                SavePng(m.Snap.Img, Path.Combine(folder, frame));
                var c = CropFor(m);
                if (c != null) { SavePng(c, Path.Combine(folder, crop)); cropFiles.Add((c, $"{mi + 1}  {m.T1} ms")); }
            }
            keyframes.Add(new { index = mi + 1, t = m.T1, reason = "mark", file = frame, crop, @event = desc, markId = $"m{mi + 1}" });
            markJson.Add(new
            {
                id = $"m{mi + 1}", strokes = idx, t0 = m.T0, t1 = m.T1,
                boxNorm = new[] { Math.Round(m.Box.X / origW, 4), Math.Round(m.Box.Y / origH, 4), Math.Round(m.Box.Right / origW, 4), Math.Round(m.Box.Bottom / origH, 4) },
                description = desc, frame, crop,
            });
        }

        if (cropFiles.Count > 0) SavePng(ContactSheet(cropFiles), Path.Combine(folder, "contact-sheet.png"));

        var doc = new
        {
            formatVersion = 1,
            app = "Snatch",
            coordinateSpace = "source_image_px",
            source = new { width = origW, height = origH },
            durationMs = Now,
            strokes, marks = markJson, keyframes,
            contactSheet = cropFiles.Count > 0 ? "contact-sheet.png" : null,
        };
        File.WriteAllText(Path.Combine(folder, "annotation.json"),
            JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(folder, "summary.md"), Summary(marks, origW, origH), new UTF8Encoding(false));

        var zip = folder + ".zip";
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(folder, zip);
        return zip;
    }

    /// <summary>표시 영역 + 여백만 잘라낸 이미지. 스냅샷 좌표계 기준.</summary>
    private static BitmapSource? CropFor(Mark m)
    {
        var snap = m.Snap!;
        var r = m.Box;
        r.Offset(-snap.Origin.X, -snap.Origin.Y);
        r.Inflate(CropPadPx, CropPadPx);
        r.Intersect(new Rect(0, 0, snap.Img.PixelWidth, snap.Img.PixelHeight));
        if (r.Width < 1 || r.Height < 1) return null;
        return new CroppedBitmap(snap.Img, new Int32Rect((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height));
    }

    private string Describe(Mark m, int w, int h)
    {
        var tools = m.Strokes.Where(i => _strokes[i].Active).Select(i => ToolName(_strokes[i].Tool)).Distinct();
        var b = m.Box;
        return $"{string.Join("·", tools)} {m.Strokes.Count(i => _strokes[i].Active)}획, x {b.X / w:0.00}–{b.Right / w:0.00}, y {b.Y / h:0.00}–{b.Bottom / h:0.00}";
    }

    private string Summary(List<Mark> marks, int w, int h)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# 주석 요약 (Snatch)");
        sb.AppendLine();
        sb.AppendLine("이미지부터 보세요. 표시 위치와 내용은 이미지에서 확인합니다.");
        sb.AppendLine();
        sb.AppendLine($"- 원본 크기: {w} × {h} px");
        sb.AppendLine($"- 표시 수: {marks.Count}");
        sb.AppendLine($"- 기록 길이: {Now / 1000.0:0.0}초 (첫 도형부터)");
        sb.AppendLine($"- 좌표 기준: 원본 이미지 픽셀 (자르기 무시)");
        sb.AppendLine();
        sb.AppendLine("## 표시 목록");
        for (int i = 0; i < marks.Count; i++)
            sb.AppendLine($"- m{i + 1} ({marks[i].T1} ms): {Describe(marks[i], w, h)} → crops/crop-{i + 1:00}.png, frames/frame-{i + 1:00}.png");
        sb.AppendLine();
        sb.AppendLine("## 파일");
        sb.AppendLine("- final_annotated.png: 최종 주석 결과");
        sb.AppendLine("- 00_base.png: 주석 전 원본");
        sb.AppendLine("- crops/: 표시 영역만 자른 이미지 (여백 포함)");
        sb.AppendLine("- frames/: 표시 완료 시점 전체 화면");
        sb.AppendLine("- contact-sheet.png: 크롭 한 장 요약");
        sb.AppendLine("- annotation.json: 획 좌표(x, y, 경과 ms 순서), 표시 묶음 정본");
        return sb.ToString();
    }

    private static string ToolName(string t) => t switch
    {
        "pen" => "펜", "xmark" => "지우기 영역", "arrow" => "화살표", "rect" => "사각형", "ellipse" => "원",
        "callout" => "콜아웃", "blur" => "모자이크", "spot" => "강조", "text" => "글자", "num" => "번호", _ => t,
    };

    private static BitmapSource ContactSheet(List<(BitmapSource img, string label)> frames)
    {
        const double cellW = 640, labelH = 28, gap = 12;
        int cols = frames.Count == 1 ? 1 : 2;
        int rows = (frames.Count + cols - 1) / cols;
        var cells = frames.Select(f => (f.img, f.label, h: Math.Min(480, cellW * f.img.PixelHeight / f.img.PixelWidth))).ToList();
        var rowH = new double[rows];
        for (int i = 0; i < cells.Count; i++) rowH[i / cols] = Math.Max(rowH[i / cols], cells[i].h + labelH);
        double totalH = rowH.Sum() + gap * (rows + 1);
        double totalW = cols * cellW + gap * (cols + 1);

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1C, 0x1C, 0x1F)), null, new Rect(0, 0, totalW, totalH));
            double y = gap;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i = r * cols + c;
                    if (i >= cells.Count) break;
                    var (img, label, h) = cells[i];
                    double x = gap + c * (cellW + gap);
                    dc.DrawText(new FormattedText(label, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                        new Typeface("Segoe UI"), 14, Brushes.White, 96), new Point(x + 4, y + 6));
                    dc.DrawImage(img, new Rect(x, y + labelH, cellW, h));
                }
                y += rowH[r] + gap;
            }
        }
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(totalW), (int)Math.Ceiling(totalH), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        rtb.Freeze();
        return rtb;
    }

    private static void SavePng(BitmapSource img, string path)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(img));
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        enc.Save(fs);
    }
}
