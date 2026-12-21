$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
# 1. Word: abrir con COM y validar
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_SIHM_WEBMONSTER_GR02.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$w.DisplayAlerts = 0
$doc = $w.Documents.Open($docPath)
$texto = $doc.Content.Text
"WORD - paginas: $($doc.ComputeStatistics(2))"
"SIGH: $(([regex]::Matches($texto, 'SIGH')).Count) | Monster University: $(([regex]::Matches($texto, 'Monster University')).Count) | SIHM: $(([regex]::Matches($texto, 'SIHM')).Count) | WebMonster: $(([regex]::Matches($texto, 'WebMonster')).Count) | Helados/Conos/Extras: $(([regex]::Matches($texto, 'Helado')).Count)/$(([regex]::Matches($texto, 'Cono')).Count)/$(([regex]::Matches($texto, 'Extra')).Count)"
"Imagenes: $($doc.InlineShapes.Count) | Tablas de contenido: $($doc.TablesOfContents.Count)"
$doc.Save()
$doc.Close($true)
$w.Quit()
# 2. PPTX: layouts y masters
$tmp2 = "$env:TEMP\opencode\pptx_v2"
if (Test-Path $tmp2) { Remove-Item $tmp2 -Recurse -Force }
Copy-Item "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx" "$env:TEMP\opencode\ppt_v2.zip" -Force
Expand-Archive -Path "$env:TEMP\opencode\ppt_v2.zip" -DestinationPath $tmp2 -Force
$restos = 0
foreach ($f in (Get-ChildItem "$tmp2\ppt" -Recurse -File -Include *.xml)) {
    $c = [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
    if ($c -match 'Monster|SIGH|XEUSU|PEPER') { $restos++; $f.Name }
}
"PPTX - archivos con restos: $restos"
