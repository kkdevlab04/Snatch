using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Point = System.Windows.Point;

namespace Snatch;

public partial class ToastWindow : Window
{
    private string _path;
    private readonly Settings _settings;
    private readonly DispatcherTimer _hideTimer;
    private Point _dragOrigin;
    private bool _dragArmed;
    private bool _closed;

    /// <summary>Enter → 이 파일을 편집창으로 바로 열기.</summary>
    public Action<string>? OnEdit { get; set; }

    // 포커스와 무관하게 Enter를 전역으로 확인 (다른 앱 보고 있어도 됨). 가장 최근 썸네일만 반응.
    private static ToastWindow? _latest;
    private readonly DispatcherTimer _enterTimer;
    private bool _enterDown;
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);

    public ToastWindow(string path, Settings settings)
    {
        InitializeComponent();  Win32.ExcludeFromCapture(this);   // 스크린샷에 안 찍히게
        _path = path;
        _settings = settings;
        _latest = this;
        _enterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _enterTimer.Tick += (_, _) => PollEnter();

        var name = Path.GetFileName(path);
        NameText.Text = name;
        try
        {
            var len = new FileInfo(path).Length;
            MetaText.Text = Win32.HumanSize(len);
        }
        catch { MetaText.Text = ""; }

        if (IsImage(path) && TryLoadThumb(path) is { } thumb)
        {
            IconHost.Width = 104; IconHost.Height = 72;
            FileIcon.Width = 104; FileIcon.Height = 72;
            FileIcon.Stretch = Stretch.UniformToFill;
            FileIcon.Source = thumb;
        }
        else
        {
            var ico = Win32.GetFileIcon(path, large: true);
            if (ico != null) FileIcon.Source = ico;
        }

        BuildFavButtons();

        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(4, _settings.AutoHideSeconds)) };
        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); BeginClose(); };

        Loaded += (_, _) =>
        {
            ToastManager.Register(this);
            _enterTimer.Start();
            SlideTo(0, 220);
            _hideTimer.Start();
        };
    }

    private void BuildFavButtons()
    {
        FavPanel.Children.Clear();

        // open folder
        FavPanel.Children.Add(MakeChip("✏ 편집", "편집창으로 열기 (Enter 대신 클릭)", (_, _) => EditHere()));
        FavPanel.Children.Add(MakeChip("📂 폴더", "다운로드 폴더 열기", (_, _) => OpenFolder()));

        foreach (var fav in _settings.Favorites)
        {
            var f = fav;
            FavPanel.Children.Add(MakeChip("→ " + f.Name, $"{f.Path} 로 이동", (_, _) => MoveTo(f.Path)));
        }
    }

    // 실패하면 카드에 이유를 보여줌 (이전엔 조용히 삼켜서 눌러도 아무 일 없어 보였음)
    // 편집 칩 클릭 → 이 이미지를 편집창으로 (Enter가 안 먹는 환경 대비 확실한 경로)
    private void EditHere()
    {
        if (!IsImage(_path) || OnEdit == null) { MetaText.Text = "이미지만 편집할 수 있어요"; return; }
        var p = _path;
        BeginClose();
        OnEdit.Invoke(p);
    }

    private void OpenFolder()
    {
        try
        {
            var args = File.Exists(_path) ? $"/select,\"{_path}\"" : $"\"{Path.GetDirectoryName(_path)}\"";
            Process.Start(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
        }
        catch (Exception ex) { MetaText.Text = "폴더 열기 실패: " + ex.Message; }
    }

    // 더블클릭하면 파일 실행
    private void OpenFile()
    {
        try
        {
            if (!File.Exists(_path)) { MetaText.Text = "파일이 없어요 (이동됨?)"; return; }
            Process.Start(new ProcessStartInfo(_path) { UseShellExecute = true });
            BeginClose();
        }
        catch (Exception ex) { MetaText.Text = "실행 실패: " + ex.Message; }
    }

    private Button MakeChip(string text, string tip, RoutedEventHandler onClick)
    {
        var b = new Button
        {
            Content = text,
            ToolTip = tip,
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 6, 6),
            FontSize = 11,
            Cursor = Cursors.Hand,
        };
        // rounded
        b.Template = ChipTemplate();
        b.Click += onClick;
        return b;
    }

    private static ControlTemplate ChipTemplate()
    {
        var t = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.PaddingProperty, new Thickness(10, 5, 10, 5));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(cp);
        t.VisualTree = border;
        return t;
    }

    private void MoveTo(string folder)
    {
        try
        {
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var dest = Path.Combine(folder, Path.GetFileName(_path));
            dest = Unique(dest);
            File.Move(_path, dest);
            _path = dest;
            MetaText.Text = "이동됨 → " + folder;
            _hideTimer.Stop();
            BeginClose(delayMs: 800);
        }
        catch (Exception ex)
        {
            MetaText.Text = "이동 실패: " + ex.Message;
        }
    }

    private static string Unique(string dest)
    {
        if (!File.Exists(dest)) return dest;
        var dir = Path.GetDirectoryName(dest)!;
        var name = Path.GetFileNameWithoutExtension(dest);
        var ext = Path.GetExtension(dest);
        for (int i = 1; ; i++)
        {
            var cand = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(cand)) return cand;
        }
    }

    private static readonly string[] ImgExts = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff" };
    private static bool IsImage(string p) => ImgExts.Contains(Path.GetExtension(p).ToLowerInvariant());

    private static System.Windows.Media.Imaging.BitmapImage? TryLoadThumb(string path)
    {
        try
        {
            var bi = new System.Windows.Media.Imaging.BitmapImage();
            bi.BeginInit();
            bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bi.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile;
            bi.DecodePixelWidth = 144; // thumbnail only
            bi.UriSource = new Uri(path);
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
        catch { return null; }
    }

    // ---- drag-out ----
    private void OnDragStartDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) { _dragArmed = false; if (IsImage(_path) && OnEdit != null) EditHere(); else OpenFile(); return; }   // 이미지는 더블클릭 → 편집
        _dragOrigin = e.GetPosition(this);
        _dragArmed = true;
    }

    private void OnDragMove(object sender, MouseEventArgs e)
    {
        if (!_dragArmed || e.LeftButton != MouseButtonState.Pressed) return;
        var p = e.GetPosition(this);
        if (Math.Abs(p.X - _dragOrigin.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(p.Y - _dragOrigin.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _dragArmed = false;
        if (!File.Exists(_path))
        {
            // clicked but file gone (moved) → if name click, treat as open
            return;
        }

        var data = new DataObject();
        var coll = new System.Collections.Specialized.StringCollection { _path };
        data.SetFileDropList(coll);
        _hideTimer.Stop();
        var result = DragDropEffects.None;
        try { result = DragDrop.DoDragDrop(this, data, DragDropEffects.Copy | DragDropEffects.Move); }
        catch { }

        // 드롭 성공(어딘가에 놓음) → 카드 즉시 닫기. 취소/허공이면 유지
        if (result != DragDropEffects.None) { BeginClose(); return; }
        if (!_closed) _hideTimer.Start();
    }

    // ---- hover keep-alive ----
    private void OnMouseEnterCard(object sender, MouseEventArgs e)
    {
        _hideTimer.Stop();
    }

    private void OnMouseLeaveCard(object sender, MouseEventArgs e)
    {
        if (_closed) return;
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void OnClose(object sender, RoutedEventArgs e) => BeginClose();

    private void PollEnter()
    {
        bool down = (GetAsyncKeyState(0x0D) & 0x8000) != 0;   // VK_RETURN
        if (!down) { _enterDown = false; return; }
        if (_enterDown || _closed) return;
        _enterDown = true;
        if (!ReferenceEquals(_latest, this) || !IsImage(_path)) return;   // 편집은 최신 이미지 썸네일만
        var p = _path;
        BeginClose();
        OnEdit?.Invoke(p);
    }

    public void BeginClose(int delayMs = 0)
    {
        if (_closed) return;
        _closed = true;
        _enterTimer.Stop();
        _hideTimer.Stop();
        if (delayMs > 0)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) };
            t.Tick += (_, _) => { t.Stop(); FadeOutAndClose(); };
            t.Start();
        }
        else FadeOutAndClose();
    }

    private void FadeOutAndClose()
    {
        // 투명도 디졸브 없이 오른쪽으로 밀려 나간 뒤 닫기
        var a = new DoubleAnimation(24, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        a.Completed += (_, _) => { ToastManager.Unregister(this); Close(); };
        Slide.BeginAnimation(TranslateTransform.XProperty, a);
    }

    // 오른쪽에서 밀려 들어오고 밀려 나감 (카드만, 창 투명도와 별개)
    private void SlideTo(double to, int ms)
    {
        Slide.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }
}
