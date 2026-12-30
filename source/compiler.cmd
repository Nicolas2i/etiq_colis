@echo off
cd /d "%~dp0"
set N=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
set M=C:\Windows\System32\WinMetadata
%N%\csc.exe /nologo /target:winexe /optimize /platform:x64 /codepage:65001 /win32manifest:app.manifest /win32icon:etiquette.ico /out:Etiq_Colis.exe /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Management.dll,System.Xml.dll,System.Xml.Linq.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll /r:%N%\System.Runtime.dll /r:%N%\System.Runtime.WindowsRuntime.dll /r:%M%\Windows.Foundation.winmd /r:%M%\Windows.Data.winmd /r:%M%\Windows.Storage.winmd /r:%M%\Windows.UI.winmd /resource:logo.png,logo.png /resource:imprimante.png,imprimante.png /resource:etiquette.ico,etiquette.ico Etiquettes.cs Colis.cs Style.cs Aide.cs Langue.cs Modeles.cs Retrouver.cs PortVevor.cs Reseau.cs MiseAJour.cs
exit /b %errorlevel%
