using TubaWinUi3.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Xunit;

namespace TubaWinUi3.Tests;

public sealed class ClipboardFilePayloadTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CopySourceProvidesActualStorageItemsRatherThanPathText(bool isDirectory)
    {
        var root = Directory.CreateTempSubdirectory("TubaClipboardPayload-");
        var path = Path.Combine(root.FullName, isDirectory ? "test folder" : "test file.txt");
        try
        {
            if (isDirectory) Directory.CreateDirectory(path);
            else await File.WriteAllTextAsync(path, "isolated fixture");
            var package = await ClipboardService.CreateStorageItemPackageAsync(path);
            Assert.Equal(DataPackageOperation.Copy, package.RequestedOperation);
            var view = package.GetView();
            Assert.True(view.Contains(StandardDataFormats.StorageItems));
            Assert.False(view.Contains(StandardDataFormats.Text));
            var item = Assert.Single(await view.GetStorageItemsAsync());
            Assert.Equal(path, item.Path, ignoreCase: true);
            Assert.True(item.IsOfType(isDirectory ? StorageItemTypes.Folder : StorageItemTypes.File));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task CopySourcePathProvidesOnlyTextAndPreservesSpaces()
    {
        const string path = @"C:\Fixture\test folder\test file.txt";
        var package = ClipboardService.CreateTextPackage(path);
        Assert.Equal(DataPackageOperation.Copy, package.RequestedOperation);
        var view = package.GetView();
        Assert.True(view.Contains(StandardDataFormats.Text));
        Assert.False(view.Contains(StandardDataFormats.StorageItems));
        Assert.Equal(path, await view.GetTextAsync());
    }

    [Fact]
    public void WidgetFileMenuUsesTheDistinctAsyncServicePathsAndChecksBothResults()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "ComputerPage.FileMenu.cs"));
        var copyStart = source.IndexOf("Add(\"CopySource\"", StringComparison.Ordinal);
        var pathStart = source.IndexOf("Add(\"CopySourcePath\"", StringComparison.Ordinal);
        var propertiesStart = source.IndexOf("Add(\"SourceProperties\"", StringComparison.Ordinal);
        Assert.True(copyStart >= 0 && pathStart > copyStart && propertiesStart > pathStart);
        var copy = source[copyStart..pathStart];
        var text = source[pathStart..propertiesStart];
        Assert.Contains("await ClipboardService.TrySetStorageItemAsync(path)", copy);
        Assert.Contains("await ClipboardService.TrySetTextAsync(path)", text);
        Assert.Contains("if (!copied.Success)", copy);
        Assert.Contains("if (!copied.Success)", text);
        Assert.DoesNotContain("TrySetTextAsync", copy);
        Assert.DoesNotContain("TrySetStorageItemAsync", text);
    }
}
