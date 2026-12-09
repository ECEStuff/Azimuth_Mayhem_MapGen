@echo off
setlocal
set "azimuthCsc=csc.exe"
where "%azimuthCsc%" >nul 2>&1
if errorlevel 1 (
  echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
  exit /b 2
)
pushd "%~dp0"
"%azimuthCsc%" /nologo /out:OwnershipRulesTests.exe ..\SectorOwnershipRules.cs OwnershipRulesTests.cs
if errorlevel 1 (popd & exit /b 1)
OwnershipRulesTests.exe
set "azimuthResult=%ERRORLEVEL%"
popd
exit /b %azimuthResult%
