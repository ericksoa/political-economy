@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0.." || exit /b 2
if not exist "out\" mkdir out
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /main:CivicObserver.FramingTermsRunner /out:out\FramingTerms.exe ^
 Observation.cs Purchase.cs Choice.cs Decision.cs CivicPriorities.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs AdvanceChoice.cs Council.cs CouncilChecks.cs SharedSellerChecks.cs BalancedTransfer.cs TransferChecks.cs NeighborhoodRules.cs NeighborhoodChecks.cs LaborBook.cs LaborBookChecks.cs CapitalAccount.cs CapitalAccountChecks.cs DecisionClientChecks.cs ReceiptWindow.cs ReceiptWindowChecks.cs ReceiptRules.cs ReceiptRuleChecks.cs ReverseFlows.cs ReverseFlowsChecks.cs SupplyLedger.cs SupplyLedgerChecks.cs FoodLedger.cs FoodLedgerChecks.cs FoodShadow.cs FoodShadowChecks.cs RecoveryMarket.cs RecoveryBatch.cs RecoveryChecks.cs FirmMarket.cs FirmBatch.cs LearningStudy.cs LearningChecks.cs PolicyStudy.cs PolicyChecks.cs ElectionStudy.cs ElectionChecks.cs WealthStudy.cs WealthChecks.cs JobsStudy.cs JobsChecks.cs WarehouseStudy.cs WarehouseChecks.cs MarginsStudy.cs MarginsChecks.cs WholesaleStudy.cs WholesaleChecks.cs ReliabilityStudy.cs ReliabilityChecks.cs QualityStudy.cs QualityChecks.cs RefillStudy.cs RefillChecks.cs LiquidityStudy.cs LiquidityChecks.cs CreditStudy.cs CreditChecks.cs BankingStudy.cs BankingChecks.cs DebtStudy.cs DebtChecks.cs FramingStudy.cs FramingChecks.cs PriceStudy.cs PriceChecks.cs SequenceStudy.cs SequenceChecks.cs CapacityStudy.cs CapacityChecks.cs FirmChecks.cs FirmBatchChecks.cs Checks.cs Tests\Firms.cs Tests\Policy.cs Tests\Credit.cs Tests\Framing.cs Tests\FramingTerms.cs
if errorlevel 1 exit /b 1
if "%~1"=="" exit /b 0
if "%~2"=="" exit /b 2
out\FramingTerms.exe "%~1" "%~2"
exit /b %ERRORLEVEL%
