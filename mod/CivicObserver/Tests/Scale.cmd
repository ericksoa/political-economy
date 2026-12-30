@echo off
setlocal EnableExtensions DisableDelayedExpansion
if "%~1"=="" goto usage
if not "%~2"=="" goto usage
set "destination=%~f1"
if exist "%destination%" goto usage
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /main:CivicObserver.Scale /out:out\Scale.exe ^
  Choice.cs Council.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs Tests\Scale.cs
if errorlevel 1 goto failed
out\Scale.exe "%destination%"
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
:usage
echo Usage: Tests\Scale.cmd "new private directory"
exit /b 2
