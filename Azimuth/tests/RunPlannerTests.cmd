@echo off
setlocal
set "azimuthCsc=csc.exe"
where "%azimuthCsc%" >nul 2>&1
if errorlevel 1 (
  echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
  exit /b 1
)
pushd "%~dp0"
"%azimuthCsc%" /nologo /out:TerritoryPlannerTests.exe /main:Azimuth.TerritoryPlannerTests ..\TerritoryPlanner.cs TerritoryPlannerTests.cs
if errorlevel 1 (popd & exit /b 1)
TerritoryPlannerTests.exe
set "azimuthResult=%ERRORLEVEL%"
popd
exit /b %azimuthResult%
