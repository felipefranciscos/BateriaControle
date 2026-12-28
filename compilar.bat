@echo off
cd /d "%~dp0"
set WM=%WINDIR%\System32\WinMetadata
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 /out:BateriaControle.exe /lib:"%FW%\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:"%FW%\System.Xaml.dll" /r:"%WM%\Windows.Devices.winmd" /r:"%WM%\Windows.Foundation.winmd" /r:"%WM%\Windows.Storage.winmd" /r:"%FW%\System.Runtime.dll" /r:"%FW%\System.Runtime.WindowsRuntime.dll" /r:"%FW%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll Controle.cs Fones.cs FastPair.cs Celulares.cs Iphone.cs Regras.cs Relogio.cs Widget.cs
