@echo off
setlocal
cd /d "%~dp0"
dotnet publish ImeRightShow.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
if errorlevel 1 exit /b 1
echo.
echo Build complete: %~dp0publish\ImeRightShow.exe
endlocal
