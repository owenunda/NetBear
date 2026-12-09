using static NetBear.Native;

namespace NetBear;

internal static class GpuUsage
{
    // Igual que el Administrador de tareas: suma el uso de todos los procesos en cada motor
    // (3D, copia, video…) y reporta el motor más ocupado.
    // Instancia: "pid_1234_luid_0x0_0xC4A2_phys_0_eng_0_engtype_3D" → motor "luid_0x0_0xC4A2_phys_0_eng_0_engtype_3D".
    public static double Aggregate(IEnumerable<(string Instance, double Percent)> samples)
    {
        var perEngine = new Dictionary<string, double>();
        foreach (var (instance, percent) in samples)
        {
            int start = instance.IndexOf("luid_", StringComparison.Ordinal);
            string engine = start >= 0 ? instance[start..] : instance;
            perEngine[engine] = perEngine.GetValueOrDefault(engine) + percent;
        }
        return perEngine.Count == 0 ? 0 : Math.Clamp(perEngine.Values.Max(), 0, 100);
    }
}

// Lee los contadores de rendimiento "GPU Engine" (Windows 10 1709+, sin permisos de administrador).
internal sealed unsafe class GpuMeter : IMeter
{
    const double IdleBelowPercent = 5;
    const string CounterPath = @"\GPU Engine(*)\Utilization Percentage";

    nint _query, _counter;

    public GpuMeter()
    {
        nint query;
        if (PdhOpenQueryW(null, 0, &query) != 0) return;
        nint counter;
        fixed (char* path = CounterPath)
        {
            if (PdhAddEnglishCounterW(query, path, 0, &counter) != 0)
            {
                PdhCloseQuery(query);
                return;
            }
        }
        _query = query;
        _counter = counter;
        PdhCollectQueryData(_query); // línea base: el porcentaje sale de la diferencia entre dos muestras
    }

    public Reading Read()
    {
        if (_query == 0) return new(new(BearState.Idle, 0), Text.Unavailable("GPU"));
        double percent = GpuUsage.Aggregate(Sample());
        return new(BearAnimator.FromLoad(percent, IdleBelowPercent), $"GPU {percent:0} %");
    }

    List<(string, double)> Sample()
    {
        var samples = new List<(string, double)>();
        if (PdhCollectQueryData(_query) != 0) return samples;

        // Entre la consulta de tamaño y la lectura pueden aparecer procesos nuevos: se reintenta.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            uint size = 0, count;
            uint status = PdhGetFormattedCounterArrayW(_counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, &size, &count, null);
            if (status != PDH_MORE_DATA) return samples;

            var buffer = new byte[size];
            fixed (byte* data = buffer)
            {
                status = PdhGetFormattedCounterArrayW(_counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, &size, &count, data);
                if (status == PDH_MORE_DATA) continue;
                if (status != 0) return samples;

                var items = (PDH_FMT_COUNTERVALUE_ITEM_W*)data;
                for (uint i = 0; i < count; i++)
                {
                    if (items[i].FmtValue.CStatus is not (PDH_CSTATUS_VALID_DATA or PDH_CSTATUS_NEW_DATA)) continue;
                    samples.Add((new string(items[i].szName), items[i].FmtValue.doubleValue));
                }
            }
            return samples;
        }
        return samples;
    }

    public void Dispose()
    {
        if (_query == 0) return;
        PdhCloseQuery(_query); // también libera el contador
        _query = _counter = 0;
    }
}
