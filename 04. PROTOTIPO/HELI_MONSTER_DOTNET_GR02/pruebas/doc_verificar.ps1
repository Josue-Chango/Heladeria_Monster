$ErrorActionPreference = "Stop"
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$w.DisplayAlerts = 0
$doc = $w.Documents.Open($docPath, $false, $true)
$texto = $doc.Content.Text
$s = ([regex]::Matches($texto, "SIHM")).Count
$sg = ([regex]::Matches($texto, "SIGH")).Count
$wm = ([regex]::Matches($texto, "WebMonster")).Count
$mu = ([regex]::Matches($texto, "Monster University")).Count
$pep = ([regex]::Matches($texto, "PEPER")).Count
$hed = ([regex]::Matches($texto, "HEHEL")).Count
"PAGINAS: $($doc.ComputeStatistics(2))"
"SIHM: $s | SIGH: $sg | WebMonster: $wm | MonsterUniversity: $mu | PEPER: $pep | HEHEL: $hed"
$doc.Close($false)
$w.Quit()
