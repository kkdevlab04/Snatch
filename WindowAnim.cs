using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Snatch;

/// <summary>창이 뜰 때·캡처 순간의 짧은 애니메이션. 창 위치와 내용은 건드리지 않음.</summary>
public static class WindowAnim
{
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);

    /// <summary>셔터 효과: 캡처한 영역(화면 절대 좌표, 물리 px) 위에만 잠깐 하얗게 번쩍이고 사라짐. 캡처 저장 직후에 호출.</summary>
    // 셔터 창은 한 번만 만들고 재사용 (캡처마다 창을 새로 만들면 첫 프레임이 늦어 버벅임)
    private static Window? _flash;
    private static System.Windows.Shapes.Rectangle? _flashFill;

    public static void ShutterFlash(int x, int y, int w, int h, int ms = 260)
    {
        if (_flash == null) CreateFlash();
        var win = _flash!;
        var fill = _flashFill!;

        win.Show();   // 숨겨져 있었으면 다시 보이기만 함
        SetWindowPos(new WindowInteropHelper(win).Handle, new IntPtr(-1), x, y, w, h, 0x10);   // 영역 위치·크기(물리 px), NOACTIVATE

        fill.Opacity = 0.35;
        var a = new DoubleAnimation(0.35, 0, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
        };
        a.Completed += (_, _) => win.Hide();
        fill.BeginAnimation(UIElement.OpacityProperty, a);
    }

    private static void CreateFlash()
    {
        _flashFill = new System.Windows.Shapes.Rectangle { Fill = Brushes.White, Opacity = 0, Stretch = Stretch.Fill };
        _flash = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000, Top = -10000, Width = 10, Height = 10,   // 평소엔 화면 밖
            Content = _flashFill,
        };
        _flash.Show();
        Win32.ExcludeFromCapture(_flash);   // 번쩍임이 다음 캡처에 찍히지 않게
        _flash.Hide();
    }
}
