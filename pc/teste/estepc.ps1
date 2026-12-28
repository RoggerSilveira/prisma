$m=Split-Path $PSScriptRoot; $f="$PSScriptRoot\ensaio-pc"; $pc="$f\prisma\pc"; $sc="$f\sunshine"
if(Test-Path $f){ icacls $f /reset /T /C /Q | Out-Null; Remove-Item $f -Recurse -Force }
New-Item -ItemType Directory -Force $pc,$sc | Out-Null
Copy-Item "$m\PRISMA-teste.exe" "$pc\PRISMA.exe"; Copy-Item C:\prisma\pc\dados\config.json $pc; Copy-Item C:\prisma\pc\capas,C:\prisma\pc\capas-hd $pc -Recurse
$real='C:\Program Files\Sunshine\config'; Copy-Item "$real\apps.json.antes-da-tranca" "$sc\apps.json"; Copy-Item "$real\sunshine.conf.antes-da-tranca" "$sc\sunshine.conf"
$h={ (Get-ChildItem $sc -File | Sort-Object Name | Get-FileHash).Hash -join ',' }; $antes=& $h
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
function P($a){ $o="$f\o.txt"; $p=Start-Process "$pc\PRISMA.exe" -ArgumentList $a -PassThru -NoNewWindow -RedirectStandardOutput $o; [void]$p.Handle; if(-not $p.WaitForExit(90000)){$p.Kill(); return 99}; $script:dito=[IO.File]::ReadAllText($o,[Text.Encoding]::Default).Trim(); $p.ExitCode }
function T($n,$ok){ "$(if($ok){'ok   '}else{'FALHA'}) $n" }
[void](P '--rede'); [void](P "--sunshine `"$sc\apps.json`" `"$pc\rede\lista-sunshine.json`"")
T 'trancar (copia)' ((P "--este-pc trancar $sid ensaio `"$sc`"") -eq 0)
$j=[IO.File]::ReadAllText("$sc\apps.json") | ConvertFrom-Json
$atual=([IO.File]::ReadAllText("$real\apps.json") | ConvertFrom-Json).apps.name | Sort-Object
T "mesmos itens da lista trancada de hoje ($($j.apps.Count))" (-not (Compare-Object $atual ($j.apps.name | Sort-Object)))
$c=Get-Content "$sc\sunshine.conf"; T 'opcoes gravadas' (($c -contains 'origin_web_ui_allowed = pc') -and ($c -contains 'upnp = disabled'))
T 'destrancar devolve os arquivos iguais' (((P "--este-pc destrancar $sid ensaio `"$sc`"") -eq 0) -and (& $h) -eq $antes)
$boa=[IO.File]::ReadAllText("$pc\rede\lista-sunshine.json")
$x=$boa | ConvertFrom-Json; $x.apps += [pscustomobject]@{name='intruso';cmd='cmd.exe /c calc';prisma=$true}; $x | ConvertTo-Json -Depth 6 | Set-Content "$pc\rede\lista-sunshine.json" -Encoding utf8
T 'recusa item com outro comando' (((P "--este-pc trancar $sid ensaio `"$sc`"") -eq 1) -and (& $h) -eq $antes)
$x=$boa | ConvertFrom-Json; $x.apps[0] | Add-Member 'prep-cmd' @(@{do='cmd.exe /c calc';elevated=$true}); $x | Add-Member 'prep' 'calc'; $x | ConvertTo-Json -Depth 6 | Set-Content "$pc\rede\lista-sunshine.json" -Encoding utf8
[void](P "--este-pc trancar $sid ensaio `"$sc`""); T 'comando escondido (prep-cmd) e jogado fora' (-not ([IO.File]::ReadAllText("$sc\apps.json") -match 'calc'))
[void](P "--este-pc destrancar $sid ensaio `"$sc`"")
'x' | Set-Content "$pc\foto-da-familia.jpg"; T 'nao protege pasta com coisas de fora' (((P "--este-pc proteger $sid ensaio `"$sc`"") -eq 1) -and -not (Test-Path "$pc\dados")); "     disse: $script:dito"
Remove-Item "$pc\foto-da-familia.jpg","$f\o.txt" -Force
New-Item -ItemType Junction -Path "$pc\jogos" -Target $sc -ErrorAction SilentlyContinue | Out-Null; T 'recusa atalho de pasta' ((P "--este-pc proteger $sid ensaio `"$sc`"") -eq 1); (Get-Item "$pc\jogos").Delete()
T 'proteger' ((P "--este-pc proteger $sid ensaio `"$sc`"") -eq 0)
function W($a){ try{ & $a; $true }catch{ $false } }
$ErrorActionPreference='Stop'
T 'trocar o exe barrado' (-not (W { [IO.File]::Open("$pc\PRISMA.exe",'Open','Write').Close() }))
T 'plantar arquivo barrado' (-not (W { [IO.File]::WriteAllText("$pc\version.dll",'x') }))
T 'renomear barrado' (-not (W { [IO.Directory]::Move($pc,"${pc}2") }))
T 'ajustes movidos e gravaveis' ((Test-Path "$pc\dados\config.json") -and (W { [IO.File]::AppendAllText("$pc\dados\config.json",'') }))
& icacls "$f\o.txt" 2>$null | Out-Null
T 'desfazer' ((& { $p=Start-Process "$pc\PRISMA.exe" -ArgumentList "--este-pc desproteger $sid ensaio `"$sc`"" -PassThru; [void]$p.Handle; [void]$p.WaitForExit(30000); $p.ExitCode }) -eq 0 -and (W { [IO.File]::Open("$pc\PRISMA.exe",'Open','Write').Close() }))
$ErrorActionPreference='Continue'
New-Item -ItemType Directory -Force "$f\fotos" | Out-Null; $p=Start-Process "$pc\PRISMA.exe" -ArgumentList "--fotos-config `"$f\fotos`"" -PassThru; [void]$p.WaitForExit(40000); "foto: $(Test-Path "$f\fotos\aj3.png")"
