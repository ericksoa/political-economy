@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 2
if not exist "out\" mkdir out
set "source=Benchmark.cs"
if /i "%~1"=="poll" set "source=PollBenchmark.cs"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /out:out\Benchmark.exe Choice.cs Council.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs %source%
if errorlevel 1 exit /b 2
out\Benchmark.exe "%~1" "%~2"
exit /b %ERRORLEVEL%
