$ErrorActionPreference = "Stop"
$tmp = "$env:TEMP\opencode\docx_v"
# Word: marcos de la portada
$doc = [IO.File]::ReadAllText("$tmp\word\document.xml", [Text.Encoding]::UTF8)
$doc = $doc.Replace('Monster University', 'Heladería Master Monster')
[IO.File]::WriteAllText("$tmp\word\document.xml", $doc, (New-Object Text.UTF8Encoding $false))
# Verificar headers/footers del Word
foreach ($f in (Get-ChildItem "$tmp\word" -Filter 'f*.xml')) {
    $c = [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
    if ($c -match 'Monster|SIGH') { $f.Name + " contiene restos" }
}
# Reempaquetar
$salida = "05. DOCUMENTACIÓN\REPORTES_SIHM_WEBMONSTER_GR02.docx"
$zipTemp = "$env:TEMP\opencode\salida2_docx.zip"
if (Test-Path $zipTemp) { Remove-Item $zipTemp -Force }
$items = (Get-ChildItem $tmp -Force) | Select-Object -ExpandProperty FullName
Compress-Archive -LiteralPath $items -DestinationPath $zipTemp -Force
Copy-Item $zipTemp $salida -Force
"DOCX ACTUALIZADO"
