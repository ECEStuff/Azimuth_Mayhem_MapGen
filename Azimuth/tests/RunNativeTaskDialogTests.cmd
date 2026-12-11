@echo off
setlocal
cd /d "%~dp0"
where csc.exe >nul 2>&1
if errorlevel 1 (
    echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
    exit /b 1
)
set "OUT=%TEMP%\AzimuthNativeTaskDialogTests-%RANDOM%-%RANDOM%.exe"
set "ARCH=%~1"
if /i "%ARCH%"=="x86" (shift) else if /i "%ARCH%"=="x64" (shift) else (set "ARCH=anycpu")
csc.exe /nologo /target:exe /platform:%ARCH% /codepage:65001 /out:"%OUT%" /win32manifest:..\Properties\app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll NativeTaskDialogTests.cs ..\NativeTaskDialog.cs ..\NativeTaskDialogConfig.cs
if errorlevel 1 exit /b 1
"%OUT%" %1 %2 %3 %4 %5 %6 %7 %8 %9
set "RESULT=%ERRORLEVEL%"
del "%OUT%"
exit /b %RESULT%
