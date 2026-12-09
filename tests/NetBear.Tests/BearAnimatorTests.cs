namespace NetBear.Tests;

public class BearAnimatorTests
{
    [Theory]
    [InlineData(false, 0, BearState.Hibernating)]
    [InlineData(false, 50_000_000, BearState.Hibernating)]
    [InlineData(true, 0, BearState.Idle)]
    [InlineData(true, 10239, BearState.Idle)]
    [InlineData(true, 10240, BearState.Running)]
    [InlineData(true, 50_000_000, BearState.Running)]
    public void FromNetwork_ChoosesByConnectionAndTraffic(bool connected, double totalBps, BearState expected) =>
        Assert.Equal(expected, BearAnimator.FromNetwork(connected, totalBps).State);

    [Theory]
    [InlineData(10240, 200)]          // 10 KB/s
    [InlineData(327680, 120)]         // 320 KB/s: punto medio logarítmico
    [InlineData(10485760, 40)]        // 10 MB/s
    [InlineData(1e12, 40)]            // por encima del máximo se limita
    public void FromNetwork_UsesLogScaleWhenRunning(double totalBps, int expectedMs) =>
        Assert.Equal(expectedMs, BearAnimator.GetFrameIntervalMs(BearAnimator.FromNetwork(true, totalBps)));

    [Theory]
    [InlineData(0, BearState.Idle)]
    [InlineData(4.9, BearState.Idle)]
    [InlineData(5, BearState.Running)]
    [InlineData(100, BearState.Running)]
    public void FromLoad_IsIdleBelowThreshold(double percent, BearState expected) =>
        Assert.Equal(expected, BearAnimator.FromLoad(percent, idleBelow: 5).State);

    [Theory]
    [InlineData(40, 200)]             // en el umbral: lo más lento
    [InlineData(70, 120)]             // punto medio lineal entre 40 y 100
    [InlineData(100, 40)]
    [InlineData(150, 40)]             // un porcentaje fuera de rango se limita
    public void FromLoad_UsesLinearScaleWhenRunning(double percent, int expectedMs) =>
        Assert.Equal(expectedMs, BearAnimator.GetFrameIntervalMs(BearAnimator.FromLoad(percent, idleBelow: 40)));

    [Fact]
    public void GetFrameIntervalMs_FixedForHibernatingAndIdle()
    {
        Assert.Equal(500, BearAnimator.GetFrameIntervalMs(BearAnimator.FromNetwork(false, 0)));
        Assert.Equal(250, BearAnimator.GetFrameIntervalMs(BearAnimator.FromNetwork(true, 0)));
    }
}
