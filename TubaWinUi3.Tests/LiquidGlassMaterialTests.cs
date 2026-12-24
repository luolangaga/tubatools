using SkiaSharp;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class LiquidGlassMaterialTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void GlassIdentityIsAdditive(int mode, bool expected)
    {
        Assert.Equal(3, WidgetMaterial.ClearGlass);
        Assert.Equal(4, WidgetMaterial.LiquidGlass);
        Assert.Equal(expected, WidgetMaterial.IsGlass(mode));
    }

    [Fact]
    public void MissingOwnedImageDoesNotFallBackToDesktop()
    {
        Assert.Null(WidgetMaterial.ReadLightMap(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png")));
    }

    [Fact]
    public void ReadsOnlyBoundedSourceLuminanceWithSeparateDarkAndLightAreas()
    {
        string path=Path.Combine(Path.GetTempPath(), "tuba-optics-" + Guid.NewGuid() + ".png");
        try
        {
            using (var bitmap=new SKBitmap(320,160))
            using (var canvas=new SKCanvas(bitmap))
            using (var light=new SKPaint { Color = new SKColor(220,220,220) })
            {
                canvas.Clear(new SKColor(18,18,18)); canvas.DrawRect(160,0,160,160,light);
                using var stream=File.Create(path);
                using var encoded=bitmap.Encode(SKEncodedImageFormat.Png,100);
                encoded.SaveTo(stream);
            }
            var map=Assert.IsType<WidgetMaterial.LightMap>(WidgetMaterial.ReadLightMap(path));
            Assert.InRange(map.Width,1,96); Assert.Equal(map.Width/2,map.Height);
            Assert.InRange(WidgetMaterial.GlassBrightness(map.Pixels,map.Width,map.Height,.1,.1,.25,.8),16,20);
            Assert.InRange(WidgetMaterial.GlassBrightness(map.Pixels,map.Width,map.Height,.65,.1,.25,.8),217,223);
        }
        finally {if(File.Exists(path))File.Delete(path);}
    }
}
