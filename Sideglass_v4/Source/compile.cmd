@echo off
cd /d "%~dp0"
set "fx=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%fx%\csc.exe" /nologo /unsafe /win32icon:Sideglass.ico /optimize+ /platform:x64 /target:winexe /lib:"%fx%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll /resource:Window.xaml,window /resource:mobile.html,viewer /out:Sideglass.exe Host.cs Fast.cs Wide.cs Desktop.cs Qr.cs
