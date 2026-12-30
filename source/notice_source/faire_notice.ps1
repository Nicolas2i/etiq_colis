# Etiq_Colis, © 2026 Nicolas2i, GPL v3. Crée notice_fr.pdf et notice_en.pdf dans le dossier parent, à partir de notice.html, avec Edge.
$ErrorActionPreference='Stop'; $d=$PSScriptRoot; $u=New-Object Text.UTF8Encoding $false; $nb=[string][char]160
$edge='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'; $t=[IO.File]::ReadAllText("$d\notice.html")
$jobs=foreach($lg in 'fr','en'){
  $k=if($lg -eq 'fr'){ 1 } else { 2 }
  $h=[regex]::Replace($t,'(?s)\[\[(.*?)\|\|(.*?)\]\]',{ param($m) $x=$m.Groups[$k].Value; if($lg -eq 'fr' -and $x -notmatch '^[\w'' ]+$'){ $x=[regex]::Replace($x,' (?=[:;?!»%])',$nb).Replace([string][char]0xAB+' ',[string][char]0xAB+$nb) }; $x })
  [IO.File]::WriteAllText("$d\_$lg.html",$h,$u); $o="$(Split-Path $d)\notice_$lg.pdf"; if(Test-Path $o){ Remove-Item $o }
  Start-Process $edge -PassThru -ArgumentList '--headless','--disable-gpu','--no-pdf-header-footer',"--user-data-dir=`"$env:TEMP\edge_notice_$lg`"","--print-to-pdf=`"$o`"",('"file:///'+$d.Replace('\','/').Replace(' ','%20')+"/_$lg.html`"")
}
$jobs | Wait-Process -Timeout 50
foreach($lg in 'fr','en'){ Remove-Item "$d\_$lg.html"; $o=Get-Item "$(Split-Path $d)\notice_$lg.pdf"; "$($o.Name) : $([int]($o.Length/1KB)) Ko" }
