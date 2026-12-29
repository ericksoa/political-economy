@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /target:exe /out:out\Rehearsal.exe ^
  Choice.cs Council.cs CivicPriorities.cs HouseholdMind.cs NeighborhoodRules.cs BalancedTransfer.cs Neighborhood.cs Tests\Rehearsal.cs
if errorlevel 1 goto failed
out\Rehearsal.exe
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
