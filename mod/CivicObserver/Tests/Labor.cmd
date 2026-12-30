@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /out:out\Labor.exe ^
  Choice.cs Council.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs BalancedTransfer.cs LaborBook.cs LaborPrompts.cs LaborMarket.cs Tests\Labor.cs
if errorlevel 1 goto failed
out\Labor.exe
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
