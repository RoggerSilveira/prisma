@echo off
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:prisma.ico /resource:prisma.png,prisma.png /out:PRISMA.exe /lib:"%FW%\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Security.dll MeusJogos.cs Cena.cs Som.cs Rede.cs Sessao.cs Guarda.cs Config.cs Ajustes.cs Aparelhos.cs EstePc.cs Visitante.cs
