using System;
using System.Runtime.InteropServices;
using Microsoft.Graphics.Canvas;
using Windows.Graphics.DirectX.Direct3D11;

namespace TubaWinUi3.Services;

/// <summary>GPU-only capture target and NT-handle/keyed-mutex bridge; no staging or CPU pixel reads.</summary>
internal static unsafe class LiveWallpaperGpuNative
{
    internal static readonly Guid DxgiDevice = new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
    internal static readonly Guid DxgiSurface = new("cafcb56c-6ac3-4889-bf47-9e23bbd260ec");
    internal static readonly Guid DxgiSurface1 = new("4ae63092-6327-4c1b-80ae-bfe12ea32b86");
    internal static readonly Guid DxgiResource1 = new("30961379-4609-4a41-998e-54fe567ee0c1");
    internal static readonly Guid DxgiKeyedMutex = new("9d8e1289-d7b3-465f-8126-250e349af85d");
    internal static readonly Guid Factory1 = new("770aae78-f26f-4dba-a829-253c83d1b387");
    internal static readonly Guid Device1 = new("a04bfb29-08ef-43d6-a49c-a9bdbdcbe686");
    internal static readonly Guid Texture2D = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterDesc
    {
        internal fixed char Description[128];
        internal uint VendorId, DeviceId, SubSysId, Revision;
        internal nuint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        internal uint LuidLow;
        internal int LuidHigh;
        internal readonly long Luid => ((long)LuidHigh << 32) | LuidLow;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct TextureDesc
    {
        internal uint Width, Height, MipLevels, ArraySize, Format, SampleCount, SampleQuality;
        internal uint Usage, BindFlags, CpuAccessFlags, MiscFlags;
    }

    [DllImport("d3d11.dll", ExactSpelling = true)]
    private static extern int D3D11CreateDevice(nint adapter, uint driverType, nint software,
        uint flags, nint featureLevels, uint featureLevelCount, uint sdkVersion,
        out nint device, out uint featureLevel, out nint context);
    [DllImport("dxgi.dll", ExactSpelling = true)]
    private static extern int CreateDXGIFactory1(in Guid iid, out nint factory);
    [DllImport("d3d11.dll", ExactSpelling = true)]
    internal static extern int CreateDirect3D11DeviceFromDXGIDevice(nint device, out nint inspectable);
    [DllImport("d3d11.dll", ExactSpelling = true)]
    internal static extern int CreateDirect3D11SurfaceFromDXGISurface(nint surface, out nint inspectable);
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PrintWindow(nint window, nint dc, uint flags);
    [DllImport("gdi32.dll", ExactSpelling = true)]
    internal static extern int GdiFlush();
    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    internal static extern nint GetCurrentProcess();
    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DuplicateHandle(nint sourceProcess, nint sourceHandle, nint targetProcess,
        out nint targetHandle, uint access, int inherit, uint options);

    internal static nint Slot(nint obj, int slot) => (*(nint**)obj)[slot];
    internal static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
    internal static nint Query(nint obj, Guid iid)
    {
        nint result = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Slot(obj, 0))(obj, &iid, &result));
        return result;
    }
    internal static void Release(ref nint obj)
    {
        nint p = obj; obj = 0;
        if (p != 0) ((delegate* unmanaged[Stdcall]<nint, uint>)Slot(p, 2))(p);
    }
    private static long GetLuid(nint adapter)
    {
        AdapterDesc desc = default;
        Check(((delegate* unmanaged[Stdcall]<nint, AdapterDesc*, int>)Slot(adapter, 8))(adapter, &desc));
        return desc.Luid;
    }
    internal static long DeviceLuid(nint device)
    {
        nint dxgi = 0, adapter = 0;
        try
        {
            dxgi = Query(device, DxgiDevice);
            Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(dxgi, 7))(dxgi, &adapter));
            return GetLuid(adapter);
        }
        finally { Release(ref adapter); Release(ref dxgi); }
    }
    internal static void CreateDevice(long? luid, out nint device, out nint context)
    {
        device = context = 0;
        nint factory = 0, adapter = 0;
        try
        {
            if (luid.HasValue)
            {
                Check(CreateDXGIFactory1(Factory1, out factory));
                for (uint i = 0; i < 128; i++)
                {
                    int hr = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Slot(factory, 12))(factory, i, &adapter);
                    if (hr == unchecked((int)0x887A0002)) break; // DXGI_ERROR_NOT_FOUND
                    Check(hr);
                    if (GetLuid(adapter) == luid.Value) break;
                    Release(ref adapter);
                }
                if (adapter == 0) throw new InvalidOperationException("Capture GPU is no longer available.");
            }
            // BGRA support. Hardware by default; UNKNOWN with an explicitly enumerated adapter.
            Check(D3D11CreateDevice(adapter, adapter == 0 ? 1u : 0u, 0, 0x20, 0, 0, 7,
                out device, out _, out context));
            if (luid.HasValue && DeviceLuid(device) != luid.Value)
                throw new InvalidOperationException("Capture GPU identity mismatch.");
        }
        catch { Release(ref context); Release(ref device); throw; }
        finally { Release(ref adapter); Release(ref factory); }
    }
    internal static bool ValidSize(int w, int h) => w > 0 && h > 0 &&
        w <= 8192 && h <= 8192 && (long)w * h <= 33_554_432;
    internal static nint CreateTexture(nint device, int width, int height, uint misc)
    {
        if (!ValidSize(width, height)) throw new ArgumentOutOfRangeException(nameof(width));
        TextureDesc desc = new()
        {
            Width = (uint)width, Height = (uint)height, MipLevels = 1, ArraySize = 1,
            Format = 87, SampleCount = 1, BindFlags = 0x28, MiscFlags = misc
        };
        nint texture = 0;
        Check(((delegate* unmanaged[Stdcall]<nint, TextureDesc*, nint, nint*, int>)Slot(device, 5))
            (device, &desc, 0, &texture));
        return texture;
    }
    internal static bool TryAcquire(nint mutex, ulong key)
    {
        int hr = ((delegate* unmanaged[Stdcall]<nint, ulong, uint, int>)Slot(mutex, 8))(mutex, key, 0);
        if (hr == 0) return true;
        if (hr == 0x102 || hr == unchecked((int)0x887A0027)) return false; // WAIT_TIMEOUT
        // WAIT_ABANDONED is positive but the resource is unusable.
        throw new InvalidOperationException($"Shared wallpaper mutex unavailable ({hr:X8}).");
    }
    internal static void ReleaseKey(nint mutex, ulong key) =>
        Check(((delegate* unmanaged[Stdcall]<nint, ulong, int>)Slot(mutex, 9))(mutex, key));

    internal static void CopyAndFlush(nint context, nint destination, nint source)
    {
        ((delegate* unmanaged[Stdcall]<nint, nint, nint, void>)Slot(context, 47))(context, destination, source);
        Flush(context);
    }
    internal static void Flush(nint context) =>
        ((delegate* unmanaged[Stdcall]<nint, void>)Slot(context, 111))(context);
}

internal sealed unsafe class LiveWallpaperGpuProducer : IDisposable
{
    private nint device, context, target, texture, surface, mutex, sharedHandle;
    internal long AdapterLuid { get; private set; }

    internal LiveWallpaperGpuProducer(int width, int height)
    {
        try
        {
            LiveWallpaperGpuNative.CreateDevice(null, out device, out context);
            AdapterLuid = LiveWallpaperGpuNative.DeviceLuid(device);
            target = LiveWallpaperGpuNative.CreateTexture(device, width, height, 0x200); // GDI_COMPATIBLE
            texture = LiveWallpaperGpuNative.CreateTexture(device, width, height, 0x900); // SHARED_NTHANDLE | SHARED_KEYEDMUTEX
            surface = LiveWallpaperGpuNative.Query(target, LiveWallpaperGpuNative.DxgiSurface1);
            mutex = LiveWallpaperGpuNative.Query(texture, LiveWallpaperGpuNative.DxgiKeyedMutex);
        }
        catch { Dispose(); throw; }
    }
    internal nint CreateLocalFrameHandle()
    {
        // The handle stays in this isolated helper until the verified host
        // explicitly duplicates it. Abrupt cancellation before HELLO cannot
        // leak a pre-duplicated remote handle into the parent process.
        if(sharedHandle!=0)return sharedHandle;
        nint resource=0,local=0;
        try
        {
            resource=LiveWallpaperGpuNative.Query(texture,LiveWallpaperGpuNative.DxgiResource1);
            LiveWallpaperGpuNative.Check(((delegate* unmanaged[Stdcall]<nint,nint,uint,nint,nint*,int>)
                LiveWallpaperGpuNative.Slot(resource,13))(resource,0,0x80000001,0,&local));
            sharedHandle=local;return sharedHandle;
        }
        finally{LiveWallpaperGpuNative.Release(ref resource);}
    }
    // Returns false only for a non-blocking busy mutex; every other invalid state stops capture.
    internal bool Capture(LiveWallpaperSource source)
    {
        if (!LiveWallpaperSource.TryValidate(source)) throw new InvalidOperationException("Wallpaper source changed.");
        if (!LiveWallpaperGpuNative.TryAcquire(mutex, 0)) return false;
        bool frame = false;
#if LIVE_WALLPAPER_PROBE
        long probeBegin=System.Diagnostics.Stopwatch.GetTimestamp(),probePrintStart=0,probePrintEnd=0,probeCopyStart=0;
#endif
        try
        {
            nint dc = 0;
            LiveWallpaperGpuNative.Check(((delegate* unmanaged[Stdcall]<nint, int, nint*, int>)
                LiveWallpaperGpuNative.Slot(surface, 11))(surface, 1, &dc));
            try
            {
#if LIVE_WALLPAPER_PROBE
                probePrintStart=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                if (!LiveWallpaperGpuNative.PrintWindow((nint)source.Hwnd, dc, 3))
                    throw new InvalidOperationException("Wallpaper frame unavailable.");
                LiveWallpaperGpuNative.GdiFlush();
#if LIVE_WALLPAPER_PROBE
                probePrintEnd=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            }
            finally
            {
                LiveWallpaperGpuNative.Check(((delegate* unmanaged[Stdcall]<nint, nint, int>)
                    LiveWallpaperGpuNative.Slot(surface, 12))(surface, 0));
            }
            if (!LiveWallpaperSource.TryValidate(source)) throw new InvalidOperationException("Wallpaper source changed during capture.");
#if LIVE_WALLPAPER_PROBE
            probeCopyStart=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            LiveWallpaperGpuNative.CopyAndFlush(context, texture, target);
#if LIVE_WALLPAPER_PROBE
            if(Environment.GetEnvironmentVariable("TUBA_LATENCY_HELPER_LOG") is {} probeLog)
            {
                long end=System.Diagnostics.Stopwatch.GetTimestamp();
                double Ms(long a,long b)=>(b-a)*1000d/System.Diagnostics.Stopwatch.Frequency;
                System.IO.File.AppendAllText(probeLog,FormattableString.Invariant($"{Environment.TickCount64},{Ms(probeBegin,probePrintStart):F3},{Ms(probePrintStart,probePrintEnd):F3},{Ms(probePrintEnd,probeCopyStart):F3},{Ms(probeCopyStart,end):F3}\n"));
            }
#endif
            frame = true;
            return true;
        }
        finally { LiveWallpaperGpuNative.ReleaseKey(mutex, frame ? 1ul : 0ul); }
    }
    public void Dispose()
    {
        if(sharedHandle!=0){LiveWallpaperGpuNative.CloseHandle(sharedHandle);sharedHandle=0;}
        LiveWallpaperGpuNative.Release(ref mutex);
        LiveWallpaperGpuNative.Release(ref surface);
        LiveWallpaperGpuNative.Release(ref texture);
        LiveWallpaperGpuNative.Release(ref target);
        LiveWallpaperGpuNative.Release(ref context);
        LiveWallpaperGpuNative.Release(ref device);
    }
}

/// <summary>UI-thread owned receiver. The producer is unable to overwrite its texture until Release.</summary>
internal sealed unsafe class LiveWallpaperGpuConsumer : IDisposable
{
    private nint device, context, texture, mutex;
    private IDirect3DDevice? winrtDevice;
    private IDirect3DSurface? winrtSurface;
    private bool acquired;
    internal CanvasDevice Device { get; private set; } = null!;
    internal CanvasBitmap Bitmap { get; private set; } = null!;

    private LiveWallpaperGpuConsumer() { }
    internal static LiveWallpaperGpuConsumer Open(nint duplicatedHandle, long adapterLuid, int width, int height)
    {
        var result = new LiveWallpaperGpuConsumer();
        nint device1 = 0, dxgi = 0, surface = 0, inspectable = 0;
        try
        {
            if (!LiveWallpaperGpuNative.ValidSize(width, height) || duplicatedHandle == 0 || duplicatedHandle == -1)
                throw new ArgumentException("Invalid shared wallpaper texture.");
            LiveWallpaperGpuNative.CreateDevice(adapterLuid, out result.device, out result.context);
            device1 = LiveWallpaperGpuNative.Query(result.device, LiveWallpaperGpuNative.Device1);
            Guid textureId = LiveWallpaperGpuNative.Texture2D;
            nint texture = 0;
            LiveWallpaperGpuNative.Check(((delegate* unmanaged[Stdcall]<nint, nint, Guid*, nint*, int>)
                LiveWallpaperGpuNative.Slot(device1, 48))(device1, duplicatedHandle, &textureId, &texture));
            result.texture = texture;
            LiveWallpaperGpuNative.TextureDesc desc = default;
            ((delegate* unmanaged[Stdcall]<nint, LiveWallpaperGpuNative.TextureDesc*, void>)
                LiveWallpaperGpuNative.Slot(result.texture, 10))(result.texture, &desc);
            if (desc.Width != (uint)width || desc.Height != (uint)height || desc.Format != 87 ||
                desc.ArraySize != 1 || desc.MipLevels != 1 || desc.SampleCount != 1 || (desc.MiscFlags & 0x900) != 0x900)
                throw new InvalidOperationException("Shared wallpaper descriptor mismatch.");
            result.mutex = LiveWallpaperGpuNative.Query(result.texture, LiveWallpaperGpuNative.DxgiKeyedMutex);
            dxgi = LiveWallpaperGpuNative.Query(result.device, LiveWallpaperGpuNative.DxgiDevice);
            LiveWallpaperGpuNative.Check(LiveWallpaperGpuNative.CreateDirect3D11DeviceFromDXGIDevice(dxgi, out inspectable));
            result.winrtDevice = WinRT.MarshalInterface<IDirect3DDevice>.FromAbi(inspectable);
            LiveWallpaperGpuNative.Release(ref inspectable);
            result.Device = CanvasDevice.CreateFromDirect3D11Device(result.winrtDevice);
            surface = LiveWallpaperGpuNative.Query(result.texture, LiveWallpaperGpuNative.DxgiSurface);
            LiveWallpaperGpuNative.Check(LiveWallpaperGpuNative.CreateDirect3D11SurfaceFromDXGISurface(surface, out inspectable));
            result.winrtSurface = WinRT.MarshalInterface<IDirect3DSurface>.FromAbi(inspectable);
            result.Bitmap = CanvasBitmap.CreateFromDirect3D11Surface(result.Device, result.winrtSurface, 96, CanvasAlphaMode.Ignore);
            return result;
        }
        catch { result.Dispose(); throw; }
        finally
        {
            LiveWallpaperGpuNative.Release(ref inspectable);
            LiveWallpaperGpuNative.Release(ref surface);
            LiveWallpaperGpuNative.Release(ref dxgi);
            LiveWallpaperGpuNative.Release(ref device1);
            if (duplicatedHandle != 0 && duplicatedHandle != -1) LiveWallpaperGpuNative.CloseHandle(duplicatedHandle);
        }
    }
    internal bool TryAcquire()
    {
        if (mutex == 0 || acquired) return false;
        acquired = LiveWallpaperGpuNative.TryAcquire(mutex, 1);
        return acquired;
    }
    internal void Release()
    {
        if (!acquired) return;
        acquired = false;
        // All drawing sessions must have been closed before this call.
        LiveWallpaperGpuNative.Flush(context);
        LiveWallpaperGpuNative.ReleaseKey(mutex, 0);
    }
    public void Dispose()
    {
        try { Release(); } catch { }
        try { Bitmap?.Dispose(); } catch { }
        try { Device?.Dispose(); } catch { }
        try { (winrtSurface as IDisposable)?.Dispose(); } catch { }
        try { (winrtDevice as IDisposable)?.Dispose(); } catch { }
        winrtSurface = null; winrtDevice = null;
        LiveWallpaperGpuNative.Release(ref mutex);
        LiveWallpaperGpuNative.Release(ref texture);
        LiveWallpaperGpuNative.Release(ref context);
        LiveWallpaperGpuNative.Release(ref device);
    }
}
