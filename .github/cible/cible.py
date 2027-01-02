# Fabrique l'essai ciblé à partir de reel.ps1 : le même début, puis seulement les parties demandées
import sys,re
s=open('limpide/tests/reel.ps1',encoding='utf-8-sig').read(); L=s.split('\n')
a=next(i for i,l in enumerate(L) if l.startswith('$env:LIMPIDE_ESSAI'))
b=next(i for i,l in enumerate(L) if "'barre des menus et Dock affichés'" in l)
g=next(i for i,l in enumerate(L) if l.startswith('# un vrai clic sur la goutte'))
t=next(i for i,l in enumerate(L) if l.startswith('# ---- Le PC à genoux')); f=next(i for i,l in enumerate(L) if l.startswith('foreach ($x in $lo, $fi'))
d=next(i for i,l in enumerate(L) if l.startswith('# Plantage : on tue'))
suivi='Start-Sleep 1; Get-Content "$cfg\\taches-suivi.txt" -Encoding UTF8 -ErrorAction SilentlyContinue | ForEach-Object { "suivi   $_" }; Remove-Item "$cfg\\taches-suivi.txt" -ErrorAction SilentlyContinue'
libre='"--- PC libre"; Touches 0x11, 0x10, 0x1B; Start-Sleep 2; Ok (Visible \'Tâches\') \'PC libre : Tâches ouverte\'; Get-Process taskmgr -ErrorAction SilentlyContinue | Stop-Process -Force; [Windows.Forms.SendKeys]::SendWait(\'{ESC}{ESC}\')'
sourd=r'''"--- Windows n'entend pas"; $env:LIMPIDE_ESSAI = 'sourd'; $z0 = [W]::Zone(); $q = Start-Process $Exe '--portable --discret' -PassThru
$null = Attendre { (Visible 'Limpide, Dock') -and (Visible 'Limpide, barre des menus') }; $null = Attendre { $z = [W]::Zone().Split(','); [int]$z[1] -eq 34 -and [int]$z[3] -lt 860 } 20; $z = [W]::Zone().Split(','); Ok ([int]$z[1] -eq 34 -and [int]$z[3] -lt 860) "sourd : la place est fixée quand même ($([W]::Zone()))"
Start-Sleep 6; Get-Content "$cfg\aspiration.txt" -Encoding UTF8 | Select-String 'place ' | ForEach-Object { "suivi   $_" }; Stop-Process -Id $q.Id -Force; $null = Attendre { [W]::Zone() -eq $z0 } 15; Ok ([W]::Zone() -eq $z0) "sourd, puis arrêté net : zone d'origine ($([W]::Zone()), avant $z0)"; Ok (Barre) 'et la barre de Windows est là'; $null = Attendre { -not (Get-Process Limpide -ErrorAction SilentlyContinue) } 20; Remove-Item $cfg -Recurse -Force -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force $cfg | Out-Null; '{"BureauActif":true}' | Set-Content "$cfg\config.json" -Encoding ascii'''
p=next(i for i,l in enumerate(L) if l.startswith('foreach ($x in @(@(')); r=next(i for i,l in enumerate(L) if l.startswith("    'Recopie' {")); u=next(i for i in range(r,len(L)) if L[i].rstrip().endswith("aucune erreur notée' } }"))
out=L[:a]+["if (-not (Test-Path $run)) { New-Item $run | Out-Null }; $env:LIMPIDE_ESSAI = '1'; New-Item -ItemType Directory -Force $cfg | Out-Null"]+["foreach ($x in @(,@('Recopie', 'Recopie'))) {"]+L[p+1:p+3]+["  try { switch ($x[0]) {"]+L[r:u+1]+["  } } catch { Ok $false \"recopie : $_\"; Photo '99'; Montrer '99' }; Stop-Process -Id $q.Id -Force }",'Get-Content "$cfg\\aspiration.txt" -Encoding UTF8 | Select-String "téléphone" | ForEach-Object { "suivi   $_" }; "Échecs : $script:echecs"; if ($script:echecs) { exit 1 }']
x='\n'.join(out)
open('.github/cible/cible.ps1','w',encoding='utf-8-sig').write(x)
