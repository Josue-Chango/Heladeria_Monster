$tipos = @{ "XESIS_SISTE" = @{ XESIS_CODIGO="C"; XESIS_DESCRI="T" } }
$orden = "XESIS_CODIGO"
$tiposTabla = $tipos["XESIS_SISTE"]
$cols = ($tiposTabla.Keys | Sort-Object) -join ", "
$partes = @()
foreach ($col in ($tiposTabla.Keys | Sort-Object)) {
    $tipo = $tiposTabla[$col]
    switch ($tipo) {
        "T" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(CAST($col AS NVARCHAR(MAX)), '''', '''''') + '''' END" }
        "C" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(RTRIM(CAST($col AS NVARCHAR(MAX))), '''', '''''') + '''' END" }
    }
}
$sql = "SELECT 'INSERT INTO dbo.XESIS_SISTE ($cols) VALUES (' + " + ($partes -join " + ', ' + ") + " + ');' FROM dbo.XESIS_SISTE ORDER BY $orden"
$sql | Out-File -Encoding utf8 "C:\Users\josue\AppData\Local\Temp\opencode\gen_sql.txt"
Get-Content "C:\Users\josue\AppData\Local\Temp\opencode\gen_sql.txt"
