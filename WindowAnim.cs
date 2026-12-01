using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Snatch;

/// <summary>창이 뜰 때·캡처 순간의 짧은 애니메이션. 창 위치와 내용은 건드리지 않음.</summary>
public static class WindowAnim
{
    /// <summary>창을 투명 → 원래 투명도로 부드럽게 나타냄. Show() 직후에 호출.</summary>
    public static void FadeIn(Window w, int ms = 160)
    {
        var target = w.Opacity;
        var a = new DoubleAnimation(0, target, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        w.BeginAnimation(Window.OpacityProperty, a);
        w.Opacity = target;   // 애니메이션이 끝나면 이 값으로 돌아감
    }

    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);

    /// <summary>셔터 효과: 캡처한 영역(화면 절대 좌표, 물리 px) 위에만 잠깐 하얗게 번쩍이고 사라짐. 캡처 저장 직후에 호출.</summary>
    public static void ShutterFlash(int x, int y, int w, int h, int ms = 260)
    {
        var win = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.White,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -10000, Top = -10000, Width = 10, Height = 10,   // 위치는 Loaded에서 영역에 맞춤 (처음부터 엉뚱한 곳에 뜨지 않게)
        };
        win.Loaded += (_, _) =>
        {
            Win32.ExcludeFromCapture(win);   // 번쩍임이 다음 캡처에 찍히지 않게
            SetWindowPos(new WindowInteropHelper(win).Handle, new IntPtr(-1), x, y, w, h, 0x10);   // 영역 위치·크기(물리 px), NOACTIVATE
            var a = new DoubleAnimation(0.85, 0, TimeSpan.FromMilliseconds(ms))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
            };
            a.Completed += (_, _) => win.Close();
            win.BeginAnimation(Window.OpacityProperty, a);
        };
        win.Show();
    }
}
