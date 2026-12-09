using static NetBear.Native;

namespace NetBear;

// Los valores se guardan en el registro: no reordenar.
public enum Metric { Internet = 0, Cpu = 1, Ram = 2, Gpu = 3 }

internal readonly record struct Reading(Pace Pace, string Text);

// Lo que mueve al oso. Se llama una vez por segundo; la primera lectura puede salir en 0 mientras toma la línea base.
internal interface IMeter : IDisposable
{
    Reading Read();
    void IDisposable.Dispose() { }
}

internal static class Meters
{
    public static readonly Metric[] All = [Metric.Internet, Metric.Cpu, Metric.Ram, Metric.Gpu];

    public static string Label(Metric metric) => metric switch
    {
        Metric.Cpu => "CPU",
        Metric.Ram => "RAM",
        Metric.Gpu => "GPU",
        _ => "Internet",
    };

    public static IMeter Create(Metric metric) => metric switch
    {
        Metric.Cpu => new CpuMeter(),
        Metric.Ram => new RamMeter(),
        Metric.Gpu => new GpuMeter(),
        _ => new InternetMeter(),
    };
}

internal sealed class InternetMeter : IMeter
{
    readonly NetSpeedMonitor _monitor = new();

    public Reading Read()
    {
        var speed = _monitor.Update();
        bool connected = NetSpeedMonitor.IsConnected();
        string text = connected
            ? $"↓ {SpeedFormatter.Format(speed.DownBps)}  ↑ {SpeedFormatter.Format(speed.UpBps)}"
            : Text.Offline;
        return new(BearAnimator.FromNetwork(connected, speed.Total), text);
    }
}

internal readonly record struct CpuTimes(long Idle, long Kernel, long User);

internal static class CpuUsage
{
    // El tiempo de kernel ya incluye el ocioso, así que kernel + user es el tiempo total transcurrido.
    public static double Compute(CpuTimes before, CpuTimes after)
    {
        long total = (after.Kernel - before.Kernel) + (after.User - before.User);
        if (total <= 0) return 0;
        long idle = after.Idle - before.Idle;
        return Math.Clamp(100.0 * (total - idle) / total, 0, 100);
    }
}

internal sealed class CpuMeter : IMeter
{
    const double IdleBelowPercent = 5;
    CpuTimes _previous = Sample();

    public Reading Read()
    {
        var current = Sample();
        double percent = CpuUsage.Compute(_previous, current);
        _previous = current;
        return new(BearAnimator.FromLoad(percent, IdleBelowPercent), $"CPU {percent:0} %");
    }

    static CpuTimes Sample() =>
        GetSystemTimes(out long idle, out long kernel, out long user) ? new(idle, kernel, user) : default;
}

internal sealed unsafe class RamMeter : IMeter
{
    // Windows siempre tiene buena parte de la RAM ocupada: por debajo de esto el oso se queda quieto.
    const double IdleBelowPercent = 40;
    const double BytesPerGb = 1024.0 * 1024 * 1024;

    public Reading Read()
    {
        var status = new MEMORYSTATUSEX { dwLength = (uint)sizeof(MEMORYSTATUSEX) };
        if (!GlobalMemoryStatusEx(&status) || status.ullTotalPhys == 0)
            return new(new(BearState.Idle, 0), Text.Unavailable("RAM"));

        ulong used = status.ullTotalPhys - status.ullAvailPhys;
        double percent = 100.0 * used / status.ullTotalPhys;
        return new(BearAnimator.FromLoad(percent, IdleBelowPercent),
            $"RAM {percent:0} %  ({used / BytesPerGb:0.0} {Text.Of} {status.ullTotalPhys / BytesPerGb:0.0} GB)");
    }
}
