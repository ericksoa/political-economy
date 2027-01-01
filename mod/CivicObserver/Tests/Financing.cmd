@echo off
setlocal EnableExtensions DisableDelayedExpansion
call "%~dp0Judgment.cmd"
if errorlevel 1 exit /b 1
if "%~1"=="" exit /b 0
"%~dp0..\out\Judgment.exe" --financing "%~f1"
exit /b %ERRORLEVEL%
