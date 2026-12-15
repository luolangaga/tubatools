using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Tubatools.MinecraftLauncher.Services;

/// <summary>
/// 内置皮肤模板：5 张来自 lazy neon studio「neon skins vol.1」的 CC0 皮肤，
/// 加一张全透明空白皮肤。图片以 EmbeddedResource 随 DLL 分发，避免安装目录找不到。
/// 来源：https://lazyneonstudio.itch.io/neon-skins-vol1 （CC0，可自由修改/商用）。
/// </summary>
internal static class McSkinTemplates
{
    private const string ResourcePrefix = "Tubatools.MinecraftLauncher.Skins.";

    internal readonly record struct Template(string Id, string Name, string Description, McSkinModel Model);

    public static IReadOnlyList<Template> All { get; } =
    [
        new("neon-runner", "霓虹跑者", "黑色连帽衫，粉色与青色霓虹边，经典 4 像素手臂", McSkinModel.Classic),
        new("city-pop-idol", "都市歌姬", "淡紫外套、粉色耳机、棕色长发", McSkinModel.Classic),
        new("synthwave-rider", "合成波骑手", "黑皮衣、霓虹面罩、金色短发，80 年代夜行风", McSkinModel.Classic),
        new("late-night-barista", "深夜咖啡师", "米色围裙、针织帽、暖黄滚边", McSkinModel.Classic),
        new("arcade-kid", "街机少年", "红色校队夹克、海军蓝帽子、黄与青色边", McSkinModel.Classic),
        new("blank", "空白皮肤", "全透明画布，适合从零开始画", McSkinModel.Classic)
    ];

    public static McSkinDocument Create(string id)
    {
        var template = All.FirstOrDefault(item => item.Id == id);
        if (template.Id is null || id == "blank")
            return CreateBlank(template.Model);

        try
        {
            using var stream = typeof(McSkinTemplates).Assembly
                .GetManifestResourceStream(ResourcePrefix + id + ".png");
            if (stream is null) return CreateBlank(template.Model);

            using var image = Image.Load<Rgba32>(stream);
            if (!McSkinDocument.TryValidateSize(image.Width, image.Height, out _, out _, out _))
                return CreateBlank(template.Model);

            var pixels = new byte[image.Width * image.Height * 4];
            image.CopyPixelDataTo(pixels);
            var document = new McSkinDocument(image.Width, image.Height, pixels, template.Model)
            {
                Dirty = false
            };
            return document;
        }
        catch
        {
            // 模板图片损坏时不要让「新建」直接失败，退回空白皮肤并让用户还能画。
            return CreateBlank(template.Model);
        }
    }

    private static McSkinDocument CreateBlank(McSkinModel model)
    {
        var document = McSkinDocument.CreateBlank(model);
        document.Dirty = false;
        return document;
    }
}
