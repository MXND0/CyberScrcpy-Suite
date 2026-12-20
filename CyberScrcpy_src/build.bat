@echo off
setlocal
pushd "%~dp0"
set CSC=
if exist "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" (
    set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
    set WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF
    set FX=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
) else if exist "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe" (
    set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
    set WPF=C:\Windows\Microsoft.NET\Framework\v4.0.30319\WPF
    set FX=C:\Windows\Microsoft.NET\Framework\v4.0.30319
) else (
    echo ERROR: No se encontro csc.exe - requiere .NET Framework 4.x
    exit /b 1
)

"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:cyber_icon.ico /out:..\CyberScrcpy.exe ^
  /reference:"%WPF%\PresentationFramework.dll" ^
  /reference:"%WPF%\PresentationCore.dll" ^
  /reference:"%WPF%\WindowsBase.dll" ^
  /reference:"%FX%\System.Xaml.dll" ^
  /reference:"%FX%\System.Web.Extensions.dll" ^
  /reference:"%FX%\System.Windows.Forms.dll" ^
  /reference:"%FX%\System.Drawing.dll" ^
  /reference:"%FX%\System.dll" ^
  /reference:"%FX%\System.Core.dll" ^
  Program.cs I18n.cs QrCodeGenerator.cs Models.cs AdbService.cs CompanionServer.cs ThemeEngine.cs MainWindow.cs

if %errorlevel% neq 0 (
    echo ERROR DE COMPILACION
    popd
    exit /b 1
)
echo COMPILACION EXITOSA: ..\CyberScrcpy.exe
popd
exit /b 0
