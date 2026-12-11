@echo off
setlocal
cd /d "%~dp0"
where csc.exe >nul 2>&1
if errorlevel 1 (
    echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
    exit /b 1
)
set "OUT=%TEMP%\AzimuthNativeFolderTests-%RANDOM%-%RANDOM%.exe"
csc.exe /nologo /target:exe /out:"%OUT%" /r:System.Windows.Forms.dll /r:System.Drawing.dll NativeFolderDialogTests.cs ..\NativeFolderDialog.cs ..\IFileDialog.cs ..\IShellItem.cs
if errorlevel 1 exit /b 1
"%OUT%" %*
set "RESULT=%ERRORLEVEL%"
del "%OUT%"
exit /b %RESULT%
