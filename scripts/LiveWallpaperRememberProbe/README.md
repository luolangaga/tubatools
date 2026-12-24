# Remembered provider authorization verification

Build the owned native GPU fixture in `../LiveWallpaperMaterialProbe` first. Then:

```powershell
dotnet build scripts/LiveWallpaperRememberProbe/LiveWallpaperRememberProbe.csproj -c Release -p:Platform=x64 -r win-x64
& scripts/LiveWallpaperRememberProbe/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64/LiveWallpaperRememberProbe.exe scripts/LiveWallpaperMaterialProbe/GpuLayeredSource.exe
```

This executable launches seven fresh fixture-only child processes and the explicitly owned synthetic GPU provider. The test links the real dedicated authorization storage and AtomicFile implementation, with a probe-only settings root. It verifies wrong PID/class/schema/identity, unsigned binary hash pinning, no HWND/PID/bounds/media/pixels persisted, one lazy read on a visible mode-5 client, zero work when hidden or no active mode5, unique newly launched provider recovery, changed/multiple-source refusal, ineligible foreign-root card zero captures, explicit durable revocation, and stale .bak non-resurrection. The source is never a user wallpaper or desktop shell. The fixture's top-level client is intentionally ineligible for actual pixels; the separate live-material probe validates actual capturing and frame behavior.