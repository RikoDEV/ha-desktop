using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using HaDesktop.Core.Storage;

namespace HaDesktop.Tray;

/// <summary>
/// What the app's windows are made of: acrylic over a blurred desktop, which needs GPU rendering,
/// or a solid Fluent surface, which lets the app render in software and use much less memory.
/// </summary>
internal static class WindowMaterial
{
    /// <summary>
    /// The "transparency effects" setting as it was when the app started. The rendering mode is
    /// fixed from then on, so a change in Settings only applies after a restart.
    /// </summary>
    public static bool TransparencyEnabled { get; } = PreferenceStores.Transparency.IsEnabled;

    /// <summary>Shows whichever of the window's two background layers matches the setting.</summary>
    public static void Apply(Window window, Control acrylicSurface, Control solidSurface)
    {
        acrylicSurface.IsVisible = TransparencyEnabled;
        solidSurface.IsVisible = !TransparencyEnabled;
        if (!TransparencyEnabled)
        {
            window.TransparencyLevelHint = new[] { WindowTransparencyLevel.None };
            return;
        }

        // Mica is drawn by Windows behind the window, so nothing of ours may cover it.
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == TopLevel.ActualTransparencyLevelProperty)
                acrylicSurface.IsVisible = window.ActualTransparencyLevel != WindowTransparencyLevel.Mica;
        };
        acrylicSurface.IsVisible = window.ActualTransparencyLevel != WindowTransparencyLevel.Mica;
    }

    /// <summary>Asks Windows 11 to round a window that has no system decorations; ignored everywhere else.</summary>
    public static void RoundCorners(Window window)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;

        window.Opened += (_, _) =>
        {
            if (window.TryGetPlatformHandle()?.Handle is not { } hwnd) return;
            var round = 2; // DWMWCP_ROUND
            _ = DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref round, sizeof(int));
        };
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
