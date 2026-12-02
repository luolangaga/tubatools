namespace TubaWinUi3.Models;

public sealed class HardwareInfoItem
{
    public required string Label { get; init; }

    public required string Value { get; set; }

    public string? BrandKey { get; set; }

    public bool IsVerified { get; set; }

    /// <summary>替换数据源时仍需保留的补充信息（如 WMI 报告的处理器缓存）。</summary>
    public string? SupplementalValue { get; set; }

    /// <summary>独立物理设备的完整描述；经典版仍使用聚合的 Value，全景按设备逐张展示。</summary>
    public IReadOnlyList<string> DeviceValues { get; set; } = [];

    public IReadOnlyList<HardwarePortInfo>? PortCapabilities { get; set; }

    /// <summary>该行数据仍在采集中：界面显示为占位文案，并排在列表末尾。</summary>
    public bool IsPending { get; init; }

    /// <summary>
    /// 该行采集失败。服务层只置这个标记，显示文案由界面按当前语言决定，
    /// 这样切换语言或元素回收复用时不会把已翻译的值当成数据值再翻译一次。
    /// </summary>
    public bool IsFailed { get; init; }

    public string? NicknameValue { get; set; }

    /// <summary>显示用标签：按当前界面语言翻译（Label 本身是数据键，服务内部比较仍用中文）。</summary>
    public string DisplayLabel => Services.LocalizationService.TranslateHardwareLabel(Label);

    /// <summary>
    /// 模板在 UI 线程按需取图，不在后台硬件采集时创建 SvgImageSource。
    /// 这是 XAML 绑定 getter：它抛出的异常会穿透 ABI 边界变成 stowed exception
    /// （0xc000027b，进程直接终止）且与具体硬件/显卡组合相关，所以这里永不抛异常。
    /// </summary>
    public Microsoft.UI.Xaml.Media.ImageSource? IconSource
    {
        get
        {
            try
            {
                return Services.HardwareIconService.Get(Services.HardwareIconService.KeyForLabel(Label));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[HardwareInfo] 图标加载失败（{Label}）：{ex.Message}");
                return null;
            }
        }
    }

    /// <summary>详情行提示（模板内 ToolTip 走绑定——附加属性不能用 Uid）。</summary>
    public string CopyHint => Services.LocalizationService.L("Hw_CopyHint", "点击复制");
}
