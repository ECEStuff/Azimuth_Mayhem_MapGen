@echo off
setlocal
set "azimuthCsc=csc.exe"
pushd "%~dp0"
where "%azimuthCsc%" >nul 2>&1
if errorlevel 1 (
  echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
  set "azimuthResult=1"
  goto finish
)
"%azimuthCsc%" /nologo /out:RandomizerTests.exe /main:Azimuth.RandomizerTests /r:System.Core.dll ..\TypeTable.cs ..\ShipModifiers.cs ..\ShipRandomizer.cs ..\WeaponRandomizer.cs ..\WeaponModifiers.cs ..\TypeOverrideFile.cs RandomizerTestLocalization.cs RandomizerTests.cs
if errorlevel 1 (
  set "azimuthResult=1"
  goto finish
)
RandomizerTests.exe .. > RandomizerTests.log 2>&1
set "azimuthResult=%ERRORLEVEL%"
type RandomizerTests.log
:finish
echo.
echo Test exit code: %azimuthResult%
if /I not "%~1"=="--no-pause" pause
popd
exit /b %azimuthResult%
