@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler not found: %CSC%
    exit /b 1
)

echo Compiling SoftList.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 /out:SoftList.exe ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    src\Program.cs src\SoftwareItem.cs src\SoftwareScanner.cs src\Exporter.cs src\MainForm.cs

if errorlevel 1 (
    echo [FAILED] Compilation error.
    exit /b 1
)

for %%I in (SoftList.exe) do (
    echo [OK] Built SoftList.exe (%%~zI bytes)
)
