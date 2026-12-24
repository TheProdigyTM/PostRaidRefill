@echo off
setlocal
rem Goob's Post-Raid Refill - SPT 5.0 server mod.
rem Builds the server DLL and a zip. Nothing is copied into any game folder.
rem If your SPT install is not at D:\SPT 5.0, run:  BUILD.bat "C:\path\to\your\SPT"
cd /d "%~dp0Server"
set SPTARG=
if not "%~1"=="" set SPTARG=-p:SptDir="%~1"
echo Building Goob's Post-Raid Refill for SPT 5.0 ...
dotnet build Server.csproj -c Release %SPTARG%
if errorlevel 1 (
  echo.
  echo BUILD FAILED. Check the red error lines above.
  pause
  exit /b 1
)
echo.
echo Done. Zip: %~dp0Server\bin\PostRaidRefill.zip
echo Nothing was copied into any game folder.
pause
