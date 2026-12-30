@echo off
setlocal
pushd "%~dp0" || exit /b 1
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /noconfig /target:winexe /platform:x64 /optimize+ /warnaserror+ /define:DECISION ^
  /reference:System.dll /reference:System.Core.dll /reference:System.Runtime.Serialization.dll /reference:System.Xml.dll ^
  /out:DecisionLauncher.exe CivicObserverLauncher.cs
set "result=%errorlevel%"
popd
exit /b %result%
