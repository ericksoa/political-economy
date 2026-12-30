@echo off
setlocal EnableExtensions DisableDelayedExpansion
if "%~1"=="" goto usage
if not "%~2"=="" goto usage
set "study=%~f1"
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
rem Reuse ObservationGate's offline game doubles. Only Shadow.Main runs.
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /main:CivicObserver.Shadow /out:out\Shadow.exe ^
  Choice.cs Council.cs CivicPriorities.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs AdvanceChoice.cs Decision.cs Purchase.cs HouseholdSession.cs ^
  NeighborhoodRules.cs BalancedTransfer.cs Neighborhood.cs LaborBook.cs LaborPrompts.cs LaborMarket.cs LaborSession.cs ^
  CapitalAccount.cs Production.cs CapitalSession.cs Society.cs CapitalPanel.cs Tests\ObservationGate.cs Tests\Shadow.cs
if errorlevel 1 goto failed
out\Shadow.exe "%study%"
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
:usage
echo Usage: Tests\Shadow.cmd "private paired study directory"
exit /b 2
