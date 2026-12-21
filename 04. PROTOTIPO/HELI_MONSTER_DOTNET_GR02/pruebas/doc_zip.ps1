$ErrorActionPreference = "Stop"
$tmp = "$env:TEMP\opencode\docx_work"
$salida = "05. DOCUMENTACIÓN\REPORTES_SIHM_WEBMONSTER_GR02.docx"
if (Test-Path $salida) { Remove-Item $salida -Force }
$zipTemp = "$env:TEMP\opencode\salida_docx.zip"
if (Test-Path $zipTemp) { Remove-Item $zipTemp -Force }
$items = (Get-ChildItem $tmp -Force) | Select-Object -ExpandProperty FullName
Compress-Archive -LiteralPath $items -DestinationPath $zipTemp -Force
Copy-Item $zipTemp $salida -Force
"DOCX GENERADO: $salida ($([math]::Round((Get-Item $salida).Length/1KB)) KB)"
