@echo off
setlocal
cd /d "%~dp0"
if not exist dist mkdir dist
set FX=C:\Windows\Microsoft.NET\Framework64\v4.0.30319

"%FX%\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ ^
  /win32manifest:src\app.manifest ^
  /win32icon:src\app.ico ^
  /out:dist\UniversalCacheCleaner.exe ^
  /r:"%FX%\System.dll" ^
  /r:"%FX%\System.Core.dll" ^
  /r:"%FX%\System.Drawing.dll" ^
  /r:"%FX%\System.Xaml.dll" ^
  /r:"%FX%\System.Windows.Forms.dll" ^
  /r:"%FX%\WPF\WindowsBase.dll" ^
  /r:"%FX%\WPF\PresentationCore.dll" ^
  /r:"%FX%\WPF\PresentationFramework.dll" ^
  src\Models.cs src\Safety.cs src\ProcessGuard.cs src\Win32Helpers.cs src\Targets.cs src\ScannerAndEngine.cs src\GoogleUI.cs src\App.cs

if errorlevel 1 (
  echo Build failed!
  exit /b 1
)
echo Built single portable executable: dist\UniversalCacheCleaner.exe
for %%A in (dist\UniversalCacheCleaner.exe) do echo File size: %%~zA bytes
