using TubaWinUi3.Services;
using Xunit;

namespace TubaWinUi3.Tests;

/// <summary>
/// 微软官方 ISO 下载页的版本目录测试：版本名必须与真实 ProductEditionId 对应，
/// 并覆盖当前官方最新版本（26H2/25H2/24H2/23H2）与 Windows 10 22H2。
/// </summary>
public class MicrosoftOfficialServiceTests
{
    [Fact]
    public void GetAvailableEditions_MapsEveryVersionToTheRealProductEditionId()
    {
        var editions = MicrosoftOfficialService.GetAvailableEditions();

        AssertEdition(editions, "Windows 11 26H2 (家庭/专业/教育版)", "26H2", "x64", 3813);
        AssertEdition(editions, "Windows 11 26H2 (家庭/专业/教育版 ARM64)", "26H2", "ARM64", 3816);
        AssertEdition(editions, "Windows 11 25H2 (家庭/专业/教育版)", "25H2", "x64", 3262);
        AssertEdition(editions, "Windows 11 25H2 (家庭/专业/教育版 ARM64)", "25H2", "ARM64", 3265);
        AssertEdition(editions, "Windows 11 24H2 (家庭/专业/教育版)", "24H2", "x64", 3321);
        AssertEdition(editions, "Windows 11 24H2 (家庭/专业/教育版 ARM64)", "24H2", "ARM64", 3324);
        AssertEdition(editions, "Windows 11 23H2 (家庭/专业/教育版)", "23H2", "x64", 2935);
        AssertEdition(editions, "Windows 10 22H2 (家庭/专业版)", "22H2", "x64", 2618);
        AssertEdition(editions, "Windows 10 22H2 (家庭/专业版 ARM64)", "22H2", "ARM64", 2619);
    }

    [Fact]
    public void GetAvailableEditions_DoesNotReuseStaleWindowsIds()
    {
        var editions = MicrosoftOfficialService.GetAvailableEditions();

        // 2361/2379 属于旧的错误条目，查询结果只有 1 种语言，不能代表 23H2 零售版。
        Assert.DoesNotContain(editions, e => e.SkuIds.Contains(2361) || e.SkuIds.Contains(2379));
    }

    [Fact]
    public void GetAvailableEditions_OrdersLatestVersionFirst_AndEveryNameCarriesItsVersion()
    {
        var editions = MicrosoftOfficialService.GetAvailableEditions();

        Assert.All(editions, e =>
        {
            Assert.Contains(e.Version, e.Name);
            Assert.NotEmpty(e.SkuIds);
            Assert.All(e.SkuIds, id => Assert.True(id > 0));
            Assert.False(string.IsNullOrWhiteSpace(e.Product));
        });

        var versionOrder = editions.Select(e => e.Version).Distinct().ToList();
        Assert.Equal(["26H2", "25H2", "24H2", "23H2", "22H2"], versionOrder);
    }

    [Fact]
    public void DisplayName_AppendsRefreshedBuild_WithoutMutatingBaseName()
    {
        var edition = new MicrosoftEdition
        {
            Name = "Windows 11 26H2 (家庭/专业/教育版)",
            Version = "26H2",
            SkuIds = [3813],
        };

        Assert.Equal("Windows 11 26H2 (家庭/专业/教育版)", edition.DisplayName);

        edition.LatestBuild = "26300.9974";

        Assert.Equal("Windows 11 26H2 (家庭/专业/教育版) · Build 26300.9974", edition.DisplayName);
        Assert.Equal("Windows 11 26H2 (家庭/专业/教育版)", edition.Name);
    }

    private static void AssertEdition(List<MicrosoftEdition> editions, string name, string version, string arch, int skuId)
    {
        var edition = Assert.Single(editions, e => e.Name == name);
        Assert.Equal(version, edition.Version);
        Assert.Equal(arch, edition.Arch);
        Assert.Equal(new[] { skuId }, edition.SkuIds);
    }
}
