namespace NetBear;

public enum BearState { Hibernating, Idle, Running }

// Qué hace el oso y, si corre, a qué ritmo: Intensity va de 0 (lo más lento) a 1 (lo más rápido).
internal readonly record struct Pace(BearState State, double Intensity);

internal static class BearAnimator
{
    const double RunThresholdBps = 10 * 1024;
    const double MaxSpeedBps = 10 * 1024 * 1024;
    const int SlowestRunMs = 200;
    const int FastestRunMs = 40;

    // Escala logarítmica: cada x10 de velocidad acelera lo mismo, así 100 KB/s y 50 MB/s se distinguen.
    public static Pace FromNetwork(bool connected, double totalBps)
    {
        if (!connected) return new(BearState.Hibernating, 0);
        if (totalBps < RunThresholdBps) return new(BearState.Idle, 0);
        double clamped = Math.Min(totalBps, MaxSpeedBps);
        return new(BearState.Running, Math.Log(clamped / RunThresholdBps) / Math.Log(MaxSpeedBps / RunThresholdBps));
    }

    // Escala lineal: un porcentaje de uso ya está acotado entre 0 y 100.
    public static Pace FromLoad(double percent, double idleBelow) =>
        percent < idleBelow
            ? new(BearState.Idle, 0)
            : new(BearState.Running, Math.Clamp((percent - idleBelow) / (100 - idleBelow), 0, 1));

    public static int GetFrameIntervalMs(Pace pace) => pace.State switch
    {
        BearState.Hibernating => 500,
        BearState.Idle => 250,
        _ => (int)Math.Round(SlowestRunMs + (FastestRunMs - SlowestRunMs) * Math.Clamp(pace.Intensity, 0, 1)),
    };
}
