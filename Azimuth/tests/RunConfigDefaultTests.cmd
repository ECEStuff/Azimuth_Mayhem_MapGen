@echo off
setlocal
cd /d "%~dp0"
where csc.exe >nul 2>&1
if errorlevel 1 (
    echo C# compiler not found.
    echo Run from Developer Command Prompt for VS 2022.
    pause
    exit /b 1
)
set "CSC=csc.exe"
set "OUT=%TEMP%\AzimuthConfigTests-%RANDOM%-%RANDOM%.exe"
"%CSC%" /nologo /target:exe /out:"%OUT%" /r:System.Xml.Linq.dll ConfigDefaultTests.cs RandomizerTestLocalization.cs ..\GameConfigFile.cs ..\ConfigDefaultResolver.cs ..\ConfigReferenceStore.cs ..\ApplicationSettings.cs ..\GenerationPreferences.cs ..\ConfigResourceLanguages.cs
if errorlevel 1 exit /b 1
"%OUT%" "..\ConfigDefaults"
set "RESULT=%ERRORLEVEL%"
del "%OUT%"
exit /b %RESULT%
