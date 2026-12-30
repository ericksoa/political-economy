@echo off
setlocal EnableExtensions DisableDelayedExpansion
if not "%~1"=="freeze" if not "%~1"=="mini" if not "%~1"=="decision" goto usage
if "%~2"=="" goto usage
if not "%~3"=="" goto usage
set "destination=%~f2"
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /main:CivicObserver.Paired /out:out\Paired.exe ^
  Choice.cs Council.cs HouseholdMind.cs CivicPriorities.cs LocalModel.cs DecisionClient.cs ^
  BalancedTransfer.cs LaborBook.cs LaborPrompts.cs LaborMarket.cs CapitalAccount.cs Production.cs Tests\Labor.cs Tests\Paired.cs
if errorlevel 1 goto failed
out\Paired.exe "%~1" "%destination%"
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
:usage
echo Usage: Tests\Paired.cmd freeze^|mini^|decision "private study directory"
exit /b 2
