$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"
$sql = "SELECT 'INSERT INTO dbo.XESIS_SISTE (XESIS_CODIGO, XESIS_DESCRI) VALUES (' + CASE WHEN XESIS_CODIGO IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(RTRIM(CAST(XESIS_CODIGO AS NVARCHAR(MAX))), '''', '''''') + '''' END + ', ' + CASE WHEN XESIS_DESCRI IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(CAST(XESIS_DESCRI AS NVARCHAR(MAX)), '''', '''''') + '''' END + ');' FROM dbo.XESIS_SISTE ORDER BY XESIS_CODIGO"
$salida = & $sqlcmd -S localhost -E -d sihm_gr02 -f 65001 -C -Q "SET NOCOUNT ON; $sql" 2>&1
"tipo: $($salida.GetType().FullName)"
"count: $(@($salida).Count)"
$salida | ForEach-Object { "LINEA: [$_]" } | Select-Object -First 3
$inserts = @($salida | Where-Object { $_ -match '^INSERT INTO' })
"inserts filtrados: $($inserts.Count)"
