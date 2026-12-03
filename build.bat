@echo off
cd /d "%~dp0"
taskkill /im KucingKetik.exe /f >nul 2>&1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:KucingKetik.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll KucingKetik.cs
if errorlevel 1 (
  echo.
  echo Build GAGAL, cek error di atas.
  pause
  exit /b 1
)
echo Build OK -^> KucingKetik.exe
