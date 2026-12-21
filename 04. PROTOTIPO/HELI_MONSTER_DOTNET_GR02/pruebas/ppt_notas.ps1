$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$tmp2 = "$env:TEMP\opencode\pptx_v2"
$globales = @(
    @("LOGIN_DOTNET_GR02.docx", "SIHM (WebMonster)"),
    @("CRUD_DOTNET_DEPARTAMENTO.docx", "SIHM (WebMonster)"),
    @("LOGIN_conMVC_DOTNET_GR02", "WebMonster"),
    @("Monster University", "Heladería Master Monster"),
    @("Monster", "SIHM"),
    @("SIGH", "SIHM"),
    @("XEUSU", "HECUE"),
    @("PEPER", "HECLI"),
    @("sigh_gr02", "sihm_gr02")
)
$cambiados = 0
foreach ($f in (Get-ChildItem "$tmp2\ppt" -Recurse -File -Include *.xml)) {
    $c = [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
    $nuevo = $c
    foreach ($g in $globales) { $nuevo = $nuevo.Replace($g[0], $g[1]) }
    if ($nuevo -ne $c) { [IO.File]::WriteAllText($f.FullName, $nuevo, (New-Object Text.UTF8Encoding $false)); $cambiados++ }
}
"archivos XML actualizados: $cambiados"
$salida = "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx"
$zipTemp = "$env:TEMP\opencode\ppt_final_v2.zip"
if (Test-Path $zipTemp) { Remove-Item $zipTemp -Force }
$items = (Get-ChildItem $tmp2 -Force) | Select-Object -ExpandProperty FullName
Compress-Archive -LiteralPath $items -DestinationPath $zipTemp -Force
Copy-Item $zipTemp $salida -Force
"PPTX ACTUALIZADO"
