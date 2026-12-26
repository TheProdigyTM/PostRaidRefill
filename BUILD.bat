@echo off
setlocal
rem Goob's Post-Raid Refill - SPT 5.0. Builds the server mod and the client plugin (two zips).
rem Nothing is copied into any game folder.
rem If your SPT install is not at D:\SPT 5.0, run:  BUILD.bat "C:\path\to\your\SPT"
cd /d "%~dp0"
set SPTARG=
if not "%~1"=="" set SPTARG=-p:SptDir="%~1"

echo Building the server mod ...
dotnet build Server\Server.csproj -c Release %SPTARG%
if errorlevel 1 goto :fail

echo.
echo Building the client plugin ...
dotnet build Client\Client.csproj -c Release %SPTARG%
if errorlevel 1 goto :fail

echo.
echo Done.
echo   Server zip: %~dp0Server\bin\PostRaidRefill.zip
echo   Client zip: %~dp0Client\bin\PostRaidRefill.Client.zip
echo Nothing was copied into any game folder.
pause
exit /b 0

:fail
echo.
echo BUILD FAILED. Check the red error lines above and send them to Claude.
pause
exit /b 1
