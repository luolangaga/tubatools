using System.Buffers.Binary;
using System.IO;

namespace TubaWinUi3.Services.Plugins;

internal static class WidgetArtwork
{
    internal static byte[]? Read(string packageRoot,string widgetId)
    {
        try
        {
            if(string.IsNullOrEmpty(packageRoot) || !Path.IsPathFullyQualified(packageRoot)) return null;
            PluginPackageRules.Segment(widgetId);
            // IDs, never user-provided paths/URIs. Reject package-local junctions/symlinks.
            string assets=Path.Combine(packageRoot,"assets"), dir=Path.Combine(assets,"widgets");
            string file=PluginPackageRules.ResolveFile(packageRoot,"assets/widgets/"+widgetId+".png");
            if(!File.Exists(file)) return null;
            foreach(string p in new[]{packageRoot,assets,dir,file})
                if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0) return null;
            using var fs=File.OpenRead(file);
            if(fs.Length<33 || fs.Length>512*1024) return null;
            Span<byte> head=stackalloc byte[24];
            fs.ReadExactly(head);
            if(!head[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) ||
               BinaryPrimitives.ReadUInt32BigEndian(head[8..])!=13 || !head[12..16].SequenceEqual("IHDR"u8) ||
               BinaryPrimitives.ReadUInt32BigEndian(head[16..]) is 0 or >1024 ||
               BinaryPrimitives.ReadUInt32BigEndian(head[20..]) is 0 or >1024) return null;
            byte[] bytes=new byte[(int)fs.Length]; head.CopyTo(bytes); fs.ReadExactly(bytes.AsSpan(24)); return bytes;
        }
        catch (Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidDataException)
        { return null; }
    }
}
