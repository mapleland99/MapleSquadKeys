@echo off
rem Build MapleSquadKeys.exe (and KeyCheck.exe) with the C# compiler that ships with Windows (.NET Framework 4.x).
rem Nothing to install. Output goes to the "out" folder.
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo csc.exe not found: .NET Framework 4.x is required
  pause
  exit /b 1
)
if not exist out mkdir out
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Security.dll /out:out\MapleSquadKeys.exe src\MapleSquadKeys.cs src\BuffCatalog.cs
if errorlevel 1 ( pause & exit /b 1 )
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:icon.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:out\KeyCheck.exe src\KeyCheck.cs
if errorlevel 1 ( pause & exit /b 1 )
echo.
echo OK: out\MapleSquadKeys.exe, out\KeyCheck.exe
pause
