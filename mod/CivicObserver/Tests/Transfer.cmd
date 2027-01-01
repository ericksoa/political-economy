@echo off
setlocal EnableExtensions DisableDelayedExpansion
if "%~1"=="" exit /b 2
if "%~2"=="" exit /b 2
set "study=%~f1"
set "output=%~f2"
if "%~2"=="--check" set "output=--check"
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /main:CivicObserver.Transfer /out:out\Transfer.exe ^
  Choice.cs Council.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs Tests\Scale.cs Tests\Transfer.cs
if errorlevel 1 exit /b 1
out\Transfer.exe "%study%" "%output%"
exit /b %ERRORLEVEL%
