@echo off
setlocal
if "%~1"=="" (
  echo Usage: RunGenerationTests.cmd "C:\path\to\bin\Release\Azimuth.exe" [--matrix]
  exit /b 2
)
set "azimuthCsc=csc.exe"
where "%azimuthCsc%" >nul 2>&1
if errorlevel 1 (
  echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
  exit /b 2
)
"%azimuthCsc%" /nologo /out:"%~dp1Azimuth.GenerationTests.exe" /r:"%~f1" /r:"%~dp1Newtonsoft.Json.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll "%~dp0GenerationTests.cs"
if errorlevel 1 exit /b 1
pushd "%~dp0"
"%~dp1Azimuth.GenerationTests.exe" %2
set "azimuthResult=%ERRORLEVEL%"
popd
del /q "%~dp1Azimuth.GenerationTests.exe"
exit /b %azimuthResult%