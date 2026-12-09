namespace NetBear.Tests;

public class MeterTests
{
    [Fact]
    public void CpuUsage_IsBusyShareOfElapsedTime()
    {
        // Kernel incluye el tiempo ocioso: 1000 de total, 250 ocioso → 75 % ocupado.
        var before = new CpuTimes(Idle: 0, Kernel: 0, User: 0);
        var after = new CpuTimes(Idle: 250, Kernel: 600, User: 400);
        Assert.Equal(75, CpuUsage.Compute(before, after), precision: 6);
    }

    [Fact]
    public void CpuUsage_IsZeroWithoutElapsedTime()
    {
        var times = new CpuTimes(10, 20, 30);
        Assert.Equal(0, CpuUsage.Compute(times, times));
    }

    [Fact]
    public void GpuUsage_SumsProcessesPerEngineAndTakesBusiestEngine()
    {
        var samples = new (string, double)[]
        {
            ("pid_100_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 30),
            ("pid_200_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 25),
            ("pid_100_luid_0x0_0x1_phys_0_eng_3_engtype_VideoDecode", 40),
        };
        Assert.Equal(55, GpuUsage.Aggregate(samples));
    }

    [Fact]
    public void GpuUsage_IsZeroWithoutSamplesAndCappedAt100()
    {
        Assert.Equal(0, GpuUsage.Aggregate([]));
        Assert.Equal(100, GpuUsage.Aggregate([("pid_1_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 80), ("pid_2_luid_0x0_0x1_phys_0_eng_0_engtype_3D", 70)]));
    }

    [Theory]
    [InlineData(0, Metric.Internet)]
    [InlineData(1, Metric.Cpu)]
    [InlineData(2, Metric.Ram)]
    [InlineData(3, Metric.Gpu)]
    [InlineData(99, Metric.Internet)]   // valor desconocido (p. ej. de otra versión)
    [InlineData("Cpu", Metric.Internet)] // tipo inesperado
    [InlineData(null, Metric.Internet)]
    public void Settings_ParsesStoredMetric(object? stored, Metric expected) =>
        Assert.Equal(expected, Settings.ParseMetric(stored));

    [Theory]
    [InlineData(0, Language.Spanish)]
    [InlineData(1, Language.English)]
    [InlineData(7, Language.English)]    // desconocido → el idioma del sistema
    [InlineData(null, Language.English)]
    public void Settings_ParsesStoredLanguage(object? stored, Language expected) =>
        Assert.Equal(expected, Settings.ParseLanguage(stored, fallback: Language.English));

    [Theory]
    [InlineData(0x0C0A, Language.Spanish)] // es-ES
    [InlineData(0x080A, Language.Spanish)] // es-MX
    [InlineData(0x0409, Language.English)] // en-US
    [InlineData(0x040C, Language.English)] // fr-FR: cualquier otro idioma usa inglés
    public void Text_SystemLanguageFromLangId(int langId, Language expected) =>
        Assert.Equal(expected, Text.FromLangId((ushort)langId));

    [Fact]
    public void Text_SwitchesWithCurrentLanguage()
    {
        var original = Text.Current;
        try
        {
            Text.Current = Language.Spanish;
            Assert.Equal("Salir", Text.Exit);
            Text.Current = Language.English;
            Assert.Equal("Exit", Text.Exit);
        }
        finally { Text.Current = original; }
    }

    // Llamadas reales a Windows: verifican que las estructuras P/Invoke están bien definidas.
    [Theory]
    [InlineData(Metric.Internet)]
    [InlineData(Metric.Cpu)]
    [InlineData(Metric.Ram)]
    [InlineData(Metric.Gpu)]
    public void EveryMeter_ReadsWithoutThrowing(Metric metric)
    {
        using var meter = Meters.Create(metric);
        meter.Read();
        Thread.Sleep(600); // el medidor de red descarta lecturas con menos de 0,5 s entre muestras
        var reading = meter.Read();
        Assert.False(string.IsNullOrEmpty(reading.Text));
        Assert.InRange(reading.Pace.Intensity, 0, 1);
    }

    [Fact]
    public void RamMeter_ReportsPlausibleLoad()
    {
        using var meter = Meters.Create(Metric.Ram);
        Assert.Matches(@"^RAM \d{1,3} %", meter.Read().Text);
    }
}
