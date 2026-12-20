@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0"

REM Auto-detect JDK 17+
if not "%JAVA_HOME%"=="" if exist "%JAVA_HOME%\bin\javac.exe" set "JDK_HOME=%JAVA_HOME%"
if "%JDK_HOME%"=="" (
    for /d %%D in ("C:\Program Files\Eclipse Adoptium\jdk-*" "C:\Program Files\Java\jdk-*" "C:\Program Files\Microsoft\jdk-*") do (
        if exist "%%D\bin\javac.exe" set "JDK_HOME=%%D"
    )
)
if "%JDK_HOME%"=="" (
    echo ERROR: No se encontro JDK 17+. Configura JAVA_HOME.
    exit /b 1
)

REM Auto-detect Android SDK
set "SDK_DIR="
if not "%ANDROID_HOME%"=="" if exist "%ANDROID_HOME%\build-tools" set "SDK_DIR=%ANDROID_HOME%"
if "%SDK_DIR%"=="" if not "%ANDROID_SDK_ROOT%"=="" if exist "%ANDROID_SDK_ROOT%\build-tools" set "SDK_DIR=%ANDROID_SDK_ROOT%"
if "%SDK_DIR%"=="" if exist "%LOCALAPPDATA%\Android\Sdk\build-tools" set "SDK_DIR=%LOCALAPPDATA%\Android\Sdk"
if "%SDK_DIR%"=="" if exist "C:\AndroidSdk\build-tools" set "SDK_DIR=C:\AndroidSdk"
if "%SDK_DIR%"=="" (
    echo ERROR: No se encontro Android SDK. Configura ANDROID_HOME.
    exit /b 1
)

REM Pick latest installed build-tools & platform jar
set "BUILD_TOOLS="
for /f "delims=" %%B in ('dir /b /ad /o-n "%SDK_DIR%\build-tools"') do (
    if "!BUILD_TOOLS!"=="" if exist "%SDK_DIR%\build-tools\%%B\aapt2.exe" set "BUILD_TOOLS=%SDK_DIR%\build-tools\%%B"
)
set "PLATFORM_JAR="
for /f "delims=" %%P in ('dir /b /ad /o-n "%SDK_DIR%\platforms"') do (
    if "!PLATFORM_JAR!"=="" if exist "%SDK_DIR%\platforms\%%P\android.jar" set "PLATFORM_JAR=%SDK_DIR%\platforms\%%P\android.jar"
)
if "%BUILD_TOOLS%"=="" ( echo ERROR: No se encontro aapt2.exe en build-tools. & exit /b 1 )
if "%PLATFORM_JAR%"=="" ( echo ERROR: No se encontro android.jar en platforms. & exit /b 1 )

set "AAPT2=%BUILD_TOOLS%\aapt2.exe"
set "D8=%BUILD_TOOLS%\d8.bat"
set "ZIPALIGN=%BUILD_TOOLS%\zipalign.exe"
set "APKSIGNER=%BUILD_TOOLS%\apksigner.bat"
set "JAVAC=%JDK_HOME%\bin\javac.exe"
set "KEYTOOL=%JDK_HOME%\bin\keytool.exe"
set "PATH=%JDK_HOME%\bin;%PATH%"

if exist build rmdir /s /q build
mkdir build\gen build\obj build\dex

echo [1/5] Compilando recursos con aapt2...
"%AAPT2%" compile --dir res -o build\res.zip
if errorlevel 1 exit /b 1

echo [2/5] Enlazando APK base y R.java...
"%AAPT2%" link -o build\unaligned.apk -I "%PLATFORM_JAR%" --manifest AndroidManifest.xml --java build\gen build\res.zip --auto-add-overlay
if errorlevel 1 exit /b 1

echo [3/5] Compilando Java...
"%JAVAC%" --release 11 -encoding UTF-8 -cp "%PLATFORM_JAR%" -d build\obj build\gen\com\cyberscrcpy\cyberlink\R.java src\com\cyberscrcpy\cyberlink\*.java
if errorlevel 1 exit /b 1

echo [4/5] Convirtiendo a DEX con d8...
call "%D8%" --release --min-api 26 --lib "%PLATFORM_JAR%" --output build\dex build\obj\com\cyberscrcpy\cyberlink\*.class
if errorlevel 1 exit /b 1

echo [5/5] Empaquetando, alineando y firmando CyberLink.apk...
powershell -NoProfile -Command "Add-Type -AssemblyName System.IO.Compression.FileSystem; $z=[System.IO.Compression.ZipFile]::Open((Resolve-Path 'build\unaligned.apk'),'Update'); [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,(Resolve-Path 'build\dex\classes.dex'),'classes.dex') | Out-Null; $z.Dispose()"
if errorlevel 1 exit /b 1

"%ZIPALIGN%" -f 4 build\unaligned.apk build\aligned.apk
if errorlevel 1 exit /b 1

if not exist debug.keystore (
    "%KEYTOOL%" -genkeypair -v -keystore debug.keystore -storepass android -alias androiddebugkey -keypass android -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=CyberLink Debug,O=CyberScrcpy,C=US" >nul 2>&1
)

call "%APKSIGNER%" sign --ks debug.keystore --ks-pass pass:android --key-pass pass:android --out ..\CyberLink.apk build\aligned.apk
if errorlevel 1 exit /b 1

echo COMPILACION EXITOSA: ..\CyberLink.apk
