@echo off
setlocal
cd /d "%~dp0"
where csc.exe >nul 2>&1
if errorlevel 1 (
    echo C# compiler not found. Run from Developer Command Prompt for VS 2022.
    exit /b 1
)
set "OUT=%TEMP%\AzimuthThemeTests-%RANDOM%-%RANDOM%.exe"
csc.exe /nologo /target:exe /out:"%OUT%" /r:System.Drawing.dll /r:System.Windows.Forms.dll ThemeTests.cs ..\ConfigSettingsGrid.cs ..\AppearanceMode.cs ..\ApplicationSettings.cs ..\ThemeManager.cs ..\ThemePalette.cs ..\ThemeFormState.cs ..\ThemeComboBox.cs ..\ThemeChoicePainter.cs ..\ThemeArrowPainter.cs ..\ThemeCheckBox.cs ..\ThemeGateButton.cs ..\ThemeSectorMarker.cs ..\ThemeRadioButton.cs ..\ThemeTrackBar.cs ..\ThemeNumericUpDown.cs ..\ThemeToolStripComboBox.cs ..\ThemeTabControl.cs ..\ThemeGroupBox.cs ..\ThemeControlBorder.cs ..\ThemeWindowFrame.cs ..\ThemeScrollBar.cs ..\ThemeStripColors.cs ..\ThemeStripRenderer.cs ..\ActiveToolStripRenderer.cs ..\ThemeProgressBar.cs ..\ThemeToolStrip.cs ..\ThemeStripOverflow.cs
if errorlevel 1 exit /b 1
"%OUT%"
set "RESULT=%ERRORLEVEL%"
del "%OUT%"
exit /b %RESULT%
