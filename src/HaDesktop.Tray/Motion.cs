using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Controls;

namespace HaDesktop.Tray;

/// <summary>The app's motion tokens and the one transition it uses: things slide a short way into place while fading in.</summary>
internal static class Motion
{
    // Fluent's control-fast, control-normal and control-slow durations.
    public static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(83);
    public static readonly TimeSpan Normal = TimeSpan.FromMilliseconds(167);
    public static readonly TimeSpan Slow = TimeSpan.FromMilliseconds(250);

    /// <summary>False when Windows' "Animation effects" setting is off. Other systems aren't asked, so animations stay on there.</summary>
    public static bool Enabled
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return true;
            var enabled = 1;
            return !SystemParametersInfo(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, ref enabled, 0) || enabled != 0;
        }
    }

    /// <summary>Plays <paramref name="target"/> in from an offset of (<paramref name="fromX"/>, <paramref name="fromY"/>).</summary>
    public static Task EnterAsync(Control target, double fromX, double fromY, TimeSpan duration)
    {
        if (!Enabled) return Task.CompletedTask;

        var animation = new Animation
        {
            Duration = duration,
            Easing = new CubicEaseOut(),
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters = { new Setter(Control.OpacityProperty, 0d), new Setter(TranslateTransform.XProperty, fromX), new Setter(TranslateTransform.YProperty, fromY) },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters = { new Setter(Control.OpacityProperty, 1d), new Setter(TranslateTransform.XProperty, 0d), new Setter(TranslateTransform.YProperty, 0d) },
                },
            },
        };
        return animation.RunAsync(target);
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, ref int value, uint winIni);
}
