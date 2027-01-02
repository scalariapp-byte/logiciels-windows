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
out=L[:b+1]+['Start-Sleep 8; $n = Start-Process notepad -PassThru; Start-Sleep 2']+[l for l in L[g+1:g+2]]+['Get-Content "$cfg\\aspiration.txt" -Encoding UTF8 | Select-String "barre" | ForEach-Object { "suivi   $_" }; [Windows.Forms.SendKeys]::SendWait("{ESC}{ESC}")',libre,suivi,'"--- PC saturé"']+L[t+1:f+1]+[suivi,'if ($lo) { "suivi   lourd : fini $($lo.HasExited), code $($lo.ExitCode)" }; Get-Content "$cfg\\taches-erreur.txt", "$cfg\\erreurs.log" -ErrorAction SilentlyContinue',libre,suivi,'"Échecs : $script:echecs"; Stop-Process -Name Limpide -Force; if ($script:echecs) { exit 1 }']
x='\n'.join(out)
x=x.replace("Photo '97-taches'","\"suivi   lourd fini : $($lo.HasExited)\"; Photo '97-taches'")
open('.github/cible/cible.ps1','w',encoding='utf-8-sig').write(x)
