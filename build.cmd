@echo off
cd /d "%~dp0"
if not exist bin mkdir bin
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /out:bin\ChargeTray.exe src\Tray.cs src\Hid.cs src\Devices.cs
exit /b %errorlevel%
