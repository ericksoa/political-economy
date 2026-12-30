@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /target:exe /out:out\Food.exe FoodLedger.cs FoodShadow.cs Tests\Food.cs
if errorlevel 1 exit /b 1
out\Food.exe %*
exit /b %ERRORLEVEL%
