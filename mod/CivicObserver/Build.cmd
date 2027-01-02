@echo off
setlocal EnableExtensions DisableDelayedExpansion
if "%~1"=="" (
  echo Supply the Cities Skylines II installation folder as the first argument.
  exit /b 2
)
set "managed=%~f1\Cities2_Data\Managed"
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%managed%\Game.dll" (
  echo Cannot find Game.dll in the supplied installation.
  exit /b 2
)
pushd "%~dp0" || exit /b 1
if not exist "out\" mkdir out
if not exist "out\" goto failed
"%compiler%" /noconfig /nologo /langversion:5 /warnaserror+ /r:System.dll /r:System.Core.dll /r:System.Xml.dll /r:System.Runtime.Serialization.dll /target:exe /out:out\Checks.exe Observation.cs Purchase.cs Choice.cs Decision.cs CivicPriorities.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs AdvanceChoice.cs Council.cs CouncilChecks.cs SharedSellerChecks.cs BalancedTransfer.cs TransferChecks.cs NeighborhoodRules.cs NeighborhoodChecks.cs LaborBook.cs LaborBookChecks.cs CapitalAccount.cs CapitalAccountChecks.cs DecisionClientChecks.cs ReceiptWindow.cs ReceiptWindowChecks.cs ReceiptRules.cs ReceiptRuleChecks.cs ReverseFlows.cs ReverseFlowsChecks.cs SupplyLedger.cs SupplyLedgerChecks.cs FoodLedger.cs FoodLedgerChecks.cs FoodShadow.cs FoodShadowChecks.cs RecoveryMarket.cs RecoveryBatch.cs RecoveryChecks.cs FirmMarket.cs FirmBatch.cs LearningStudy.cs LearningChecks.cs PolicyStudy.cs PolicyChecks.cs ElectionStudy.cs ElectionChecks.cs WealthStudy.cs WealthChecks.cs JobsStudy.cs JobsChecks.cs WarehouseStudy.cs WarehouseChecks.cs MarginsStudy.cs MarginsChecks.cs WholesaleStudy.cs WholesaleChecks.cs ReliabilityStudy.cs ReliabilityChecks.cs QualityStudy.cs QualityChecks.cs RefillStudy.cs RefillChecks.cs LiquidityStudy.cs LiquidityChecks.cs CreditStudy.cs CreditChecks.cs BankingStudy.cs BankingChecks.cs DebtStudy.cs DebtChecks.cs FramingStudy.cs FramingChecks.cs PriceStudy.cs PriceChecks.cs SequenceStudy.cs SequenceChecks.cs CapacityStudy.cs CapacityChecks.cs FirmChecks.cs FirmBatchChecks.cs MonthStory.cs MonthStoryChecks.cs VisitPlan.cs VisitEvidence.cs VisitChecks.cs Checks.cs
if not "%errorlevel%"=="0" goto failed
".\out\Checks.exe"
if not "%errorlevel%"=="0" goto failed
rem The legacy compiler must use the game's core libraries instead of Windows mscorlib.
"%compiler%" /noconfig /nologo /langversion:5 /warnaserror+ /target:library /optimize+ /nostdlib+ /out:out\CivicObserver.dll ^
  /reference:"%managed%\mscorlib.dll" ^
  /reference:"%managed%\netstandard.dll" ^
  /reference:"%managed%\System.dll" ^
  /reference:"%managed%\System.Core.dll" ^
  /reference:"%managed%\System.Runtime.Serialization.dll" ^
  /reference:"%managed%\System.Xml.dll" ^
  /reference:"%managed%\System.Runtime.dll" ^
  /reference:"%managed%\Game.dll" ^
  /reference:"%managed%\Colossal.Core.dll" ^
  /reference:"%managed%\Colossal.Logging.dll" ^
  /reference:"%managed%\Colossal.IO.dll" ^
  /reference:"%managed%\Colossal.IO.AssetDatabase.dll" ^
  /reference:"%managed%\Colossal.Collections.dll" ^
  /reference:"%managed%\Colossal.Localization.dll" ^
  /reference:"%managed%\Colossal.UI.Binding.dll" ^
  /reference:"%managed%\Colossal.UI.dll" ^
  /reference:"%managed%\UnityEngine.CoreModule.dll" ^
  /reference:"%managed%\Unity.Entities.dll" ^
  /reference:"%managed%\Unity.Collections.dll" ^
  /reference:"%managed%\Unity.Mathematics.dll" ^
  /reference:"%managed%\Unity.Burst.dll" ^
  /reference:"%managed%\UnityEngine.IMGUIModule.dll" ^
  /reference:"%managed%\UnityEngine.TextRenderingModule.dll" ^
  Mod.cs VisitPlan.cs VisitEvidence.cs VisitBridge.cs MonthRoster.cs MonthStory.cs MonthSession.cs MonthCamera.cs MonthPanel.cs Observation.cs Purchase.cs Choice.cs Decision.cs LabChoice.cs PurchaseProbe.cs ComponentReads.cs ResidentReader.cs ObserverPanel.cs ^
  CivicPriorities.cs HouseholdMind.cs LocalModel.cs DecisionClient.cs AdvanceChoice.cs HouseholdSession.cs Council.cs Society.cs BalancedTransfer.cs NeighborhoodRules.cs NearbyHomes.cs Neighborhood.cs ^
  FirmPool.cs LaborBook.cs LaborMarket.cs LaborPrompts.cs LaborSession.cs LaborPanel.cs CapitalAccount.cs Production.cs CapitalSession.cs CapitalPanel.cs ^
  ReceiptWindow.cs ReceiptRules.cs ReceiptAudit.cs ReceiptPanel.cs OrderTrail.cs OrderPanel.cs ReverseFlows.cs RefundAudit.cs RefundPanel.cs AccessPanel.cs AccessTrial.cs AccessRoute.cs SupplyLedger.cs SupplyStudy.cs SupplyPanel.cs FoodLedger.cs FoodShadow.cs FoodPanel.cs RecoveryMarket.cs RecoveryBatch.cs RecoveryPanel.cs FirmMarket.cs FirmBatch.cs LearningStudy.cs FirmPanel.cs LearningPanel.cs PolicyStudy.cs PolicyPanel.cs ElectionStudy.cs ElectionPanel.cs WealthStudy.cs WealthPanel.cs JobsStudy.cs JobsPanel.cs WarehouseStudy.cs WarehousePanel.cs MarginsStudy.cs MarginsPanel.cs WholesaleStudy.cs WholesalePanel.cs ReliabilityStudy.cs ReliabilityPanel.cs QualityStudy.cs QualityPanel.cs RefillStudy.cs RefillPanel.cs LiquidityStudy.cs LiquidityPanel.cs CreditStudy.cs CreditPanel.cs BankingStudy.cs BankingPanel.cs DebtStudy.cs DebtPanel.cs FramingStudy.cs FramingPanel.cs PriceStudy.cs PricePanel.cs SequenceStudy.cs SequencePanel.cs CapacityStudy.cs CapacityPanel.cs JudgmentStudy.cs JudgmentPanel.cs FinancingPanel.cs
if not "%errorlevel%"=="0" goto failed
echo Built out\CivicObserver.dll
popd
exit /b 0
:failed
popd
exit /b 1
