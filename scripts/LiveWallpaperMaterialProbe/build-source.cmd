@echo off
call "C:\Program Files\Microsoft Visual Studio\18\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /nologo /std:c++20 /EHsc /O2 /DUNICODE /D_UNICODE GpuLayeredSource.cpp /Fe:GpuLayeredSource.exe /link user32.lib gdi32.lib d3d11.lib dxgi.lib dcomp.lib comctl32.lib
if errorlevel 1 exit /b 2
mt.exe /nologo /manifest GpuLayeredSource.manifest /outputresource:GpuLayeredSource.exe;#1
