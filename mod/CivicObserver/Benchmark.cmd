@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /out:out\Benchmark.exe Choice.cs HouseholdMind.cs LocalModel.cs Benchmark.cs
if errorlevel 1 exit /b 2
out\Benchmark.exe "%~1" "%~2"
exit /b %ERRORLEVEL%
