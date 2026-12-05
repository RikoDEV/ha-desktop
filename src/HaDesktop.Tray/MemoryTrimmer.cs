using System;
using System.Runtime;
using System.Threading;
using System.Threading.Tasks;

namespace HaDesktop.Tray;

/// <summary>
/// Hands memory back to the OS: after the app's rare bursts of allocation (starting up and loading
/// entity states, or building and then closing the Settings window), and on a slow timer for
/// everything in between. A tray app spends nearly all its time idle, allocating too little to
/// make the GC run a full collection on its own — so without this, each burst's high-water mark
/// stays committed and the trickle of long-lived garbage only ever accumulates.
/// </summary>
internal static class MemoryTrimmer
{
    private static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PeriodicInterval = TimeSpan.FromMinutes(30);

    private static int _pending;
    private static Timer? _periodicTimer;

    /// <summary>Schedules one compacting collection a few seconds from now, once whatever just finished has gone quiet. Calls while one is already scheduled are ignored.</summary>
    public static void TrimSoon()
    {
        if (Interlocked.Exchange(ref _pending, 1) == 1) return;

        _ = Task.Run(async () =>
        {
            await Task.Delay(SettleDelay);
            Interlocked.Exchange(ref _pending, 0);
            Trim();
        });
    }

    /// <summary>Starts the background trim that keeps a long-running session's footprint from creeping. The heap is a few megabytes, so each pass costs milliseconds.</summary>
    public static void StartPeriodicTrim() =>
        _periodicTimer ??= new Timer(_ => Trim(), null, PeriodicInterval, PeriodicInterval);

    private static void Trim()
    {
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }
}
