@echo off
cd /d "%~dp0.."
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /codepage:65001 /platform:x64 /main:T /resource:prisma.png,prisma.png /out:teste\regras.exe /lib:"%FW%\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Security.dll teste\regras.cs MeusJogos.cs Cena.cs Som.cs Rede.cs Sessao.cs EstePc.cs Visitante.cs Guarda.cs Config.cs Ajustes.cs Aparelhos.cs | findstr /v CS0618
