@echo off
setlocal EnableExtensions DisableDelayedExpansion
if "%~1"=="" exit /b 2
if "%~2"=="" exit /b 2
set "study=%~f1"
set "output=%~f2"
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /main:CivicObserver.EffortReference /out:out\EffortReference.exe ^
  Choice.cs Council.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs Tests\Scale.cs Tests\EffortReference.cs
if errorlevel 1 exit /b 1
out\EffortReference.exe "%study%" "%output%" %3
exit /b %ERRORLEVEL%
