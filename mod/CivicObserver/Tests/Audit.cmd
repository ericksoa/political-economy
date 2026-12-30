@echo off
setlocal EnableExtensions DisableDelayedExpansion
if not "%~1"=="freeze" if not "%~1"=="run" goto usage
if "%~2"=="" goto usage
if not "%~3"=="" goto usage
set "destination=%~f2"
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /out:out\Audit.exe ^
  Choice.cs Council.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs LaborPrompts.cs CivicPriorities.cs Tests\Audit.cs
if errorlevel 1 goto failed
out\Audit.exe "%~1" "%destination%"
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
:usage
echo Usage: Tests\Audit.cmd freeze^|run "private study directory"
exit /b 2
