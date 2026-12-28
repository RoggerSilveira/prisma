@echo off
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
rem "compilar.cmd teste" faz a versao com os atalhos usados so nos testes
set OUT=PRISMA.exe
set DEF=
if /i "%~1"=="teste" set OUT=PRISMA-teste.exe& set DEF=/define:TESTE
"%FW%\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:prisma.ico /resource:prisma.png,prisma.png %DEF% /out:%OUT% /lib:"%FW%\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.Security.dll MeusJogos.cs Cena.cs Som.cs Rede.cs Sessao.cs Guarda.cs Config.cs Ajustes.cs Aparelhos.cs EstePc.cs Visitante.cs
