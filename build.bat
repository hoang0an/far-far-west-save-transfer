@echo off
setlocal
cd /d "%~dp0"

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo [ERROR] Khong tim thay trinh bien dich .NET Framework 4.x csc.exe
    exit /b 1
)

echo Dang bien dich FarFarWestSaveTransfer.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:FarFarWestSaveTransfer.exe Program.cs MainForm.cs SaveCrypto.cs

if errorlevel 1 (
    echo [ERROR] Bien dich that bai!
    exit /b 1
)

echo [OK] Da tao thanh cong: "%~dp0FarFarWestSaveTransfer.exe"
exit /b 0
