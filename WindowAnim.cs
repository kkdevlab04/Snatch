using System.Windows;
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

    /// <summary>셔터 효과: 화면 전체가 잠깐 하얗게 번쩍이고 사라짐. 캡처 저장 직후에 호출.</summary>
    public static void ShutterFlash(int ms = 260)
    {
        var w = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.White,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            ResizeMode = ResizeMode.NoResize,
            Left = SystemParameters.VirtualScreenLeft,
            Top = SystemParameters.VirtualScreenTop,
            Width = SystemParameters.VirtualScreenWidth,
            Height = SystemParameters.VirtualScreenHeight,
        };
        w.Loaded += (_, _) => Win32.ExcludeFromCapture(w);   // 번쩍임이 다음 캡처에 찍히지 않게
        w.Show();
        var a = new DoubleAnimation(0.85, 0, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
        };
        a.Completed += (_, _) => w.Close();
        w.BeginAnimation(Window.OpacityProperty, a);
    }
}
