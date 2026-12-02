using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>CPU 每核心传感器名称解析：只认 "CPU Core #N"，忽略 Core Max / Core Average。</summary>
public class CpuCoreParsingTests
{
    [Theory]
    [InlineData("CPU Core #1", 1, true)]
    [InlineData("CPU Core #16", 16, true)]
    [InlineData("cpu core #7", 7, true)]
    [InlineData("CPU Core Max", 0, false)]
    [InlineData("CPU Core Average", 0, false)]
    [InlineData("CPU Total", 0, false)]
    [InlineData("CPU Core #", 0, false)]
    [InlineData("", 0, false)]
    public void TryParseCoreIndex_OnlyAcceptsNumberedCores(string name, int expected, bool ok)
    {
        Assert.Equal(ok, LiteMonitorService.TryParseCoreIndex(name, out var index));
        if (ok) Assert.Equal(expected, index);
    }
}
