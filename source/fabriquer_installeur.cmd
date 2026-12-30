@echo off
rem Recree l'application, puis Installer_Etiq_Colis.exe et, si le pilote et le manuel de VEVOR sont la, Installer_Etiq_Colis_complet.exe (a ne pas diffuser)
cd /d "%~dp0"
call "%~dp0compiler.cmd"
if errorlevel 1 exit /b 1
set C=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize /platform:x64 /codepage:65001 /win32manifest:app.manifest /win32icon:etiquette.ico /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll /resource:logo.png,logo.png
%C% /out:Desinstaller.exe Installeur.cs PortVevor.cs Reseau.cs Signature.cs
if errorlevel 1 exit /b 1
rem la licence GPL demande de fournir le code source avec l'application
set S=
for %%f in (Etiquettes.cs Colis.cs Style.cs Aide.cs Langue.cs Modeles.cs Retrouver.cs PortVevor.cs Reseau.cs MiseAJour.cs Signature.cs Installeur.cs compiler.cmd fabriquer_installeur.cmd app.manifest etiquette.ico logo.png imprimante.png README.md LICENCE.txt) do call set S=%%S%% /resource:%%f,source\%%f
set R=/resource:Etiq_Colis.exe,Etiq_Colis.exe /resource:notice_fr.pdf,notice_fr.pdf /resource:notice_en.pdf,notice_en.pdf /resource:exemples\colis_test_A4.pdf,exemples\colis_test_A4.pdf /resource:exemples\colis_test_100x150.pdf,exemples\colis_test_100x150.pdf /resource:LICENCE.txt,LICENCE.txt /resource:Desinstaller.exe,Desinstaller.exe
set I=Installeur.cs PortVevor.cs Reseau.cs Signature.cs
%C% /out:Installer_Etiq_Colis.exe %R% %S% %I%
set E=%errorlevel%
if %E%==0 if exist pilote_vevor.exe if exist manuel_vevor.pdf %C% /out:Installer_Etiq_Colis_complet.exe /resource:pilote_vevor.exe,pilote_vevor.exe /resource:manuel_vevor.pdf,manuel_vevor.pdf %R% %S% %I% || set E=1
del Desinstaller.exe
exit /b %E%