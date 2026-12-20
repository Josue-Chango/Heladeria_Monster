$ErrorActionPreference = "Stop"
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$w.DisplayAlerts = 0
$doc = $w.Documents.Open($docPath, $false, $true)
$texto = $doc.Content.Text
"SIHM: $(([regex]::Matches($texto, 'SIHM')).Count) | SIGH: $(([regex]::Matches($texto, 'SIGH')).Count) | WebMonster: $(([regex]::Matches($texto, 'WebMonster')).Count) | MonsterUniversity: $(([regex]::Matches($texto, 'Monster University')).Count) | PEPER: $(([regex]::Matches($texto, 'PEPER')).Count) | HEHEL: $(([regex]::Matches($texto, 'HEHEL')).Count) | EntityFramework: $(([regex]::Matches($texto, 'Entity Framework')).Count) | Helado: $(([regex]::Matches($texto, 'Helado')).Count)"
$doc.Close($false)
$w.Quit()
