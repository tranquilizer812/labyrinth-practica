@echo off
setlocal
cd /d "%~dp0"
call build.cmd
if errorlevel 1 exit /b 1
bin\Tests.exe evidence
if errorlevel 1 exit /b 1
bin\UiTests.exe
exit /b %errorlevel%
