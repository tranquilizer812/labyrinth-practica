@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo .NET Framework compiler not found & exit /b 1)
if not exist bin mkdir bin
"%CSC%" /nologo /define:TRACE /target:winexe /debug:full /optimize+ /out:bin\Labyrinth.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll src\Game.cs src\MainForm.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:exe /debug:full /optimize+ /out:bin\Tests.exe /reference:System.Runtime.Serialization.dll src\Game.cs tests\Tests.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:exe /debug:full /optimize+ /main:UiTests /out:bin\UiTests.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll src\Game.cs src\MainForm.cs tests\UiTests.cs
if errorlevel 1 exit /b 1
echo Build completed.
