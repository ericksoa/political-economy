@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /target:exe /main:CivicObserver.AccessChecks /out:out\Access.exe ^
  Observation.cs ComponentReads.cs ResidentReader.cs NearbyHomes.cs Council.cs Choice.cs Decision.cs ^
  Purchase.cs PurchaseProbe.cs ReceiptWindow.cs ReceiptRules.cs ReceiptAudit.cs ReceiptPanel.cs OrderTrail.cs OrderPanel.cs ReverseFlows.cs RefundAudit.cs RefundPanel.cs Tests\Receipts.cs ^
  AccessPanel.cs AccessTrial.cs AccessRoute.cs SupplyLedger.cs SupplyStudy.cs SupplyPanel.cs FoodLedger.cs FoodShadow.cs FoodPanel.cs Tests\Access.cs
if errorlevel 1 goto failed
out\Access.exe
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
exit /b 1
