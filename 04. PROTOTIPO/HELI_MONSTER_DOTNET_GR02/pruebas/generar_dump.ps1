# Genera un dump completo (DDL + datos) de sihm_gr02 como script SQL.
# Los INSERT se construyen dentro de SQL Server (evita problemas de parseo).
$ErrorActionPreference = "Stop"
# Decodificar correctamente la salida UTF-8 de sqlcmd
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"
$outFile = "03. BDD\04. DUMP\SIHM_GR02_dump_completo_sqlserver.sql"

$tablas = @(
    @{ nombre = "HECLI_CLIENTE";      orden = "HECLI_CODIGO" },
    @{ nombre = "HECUE_CUENTA";       orden = "HECUE_CODIGO" },
    @{ nombre = "HEHEL_HELADO";       orden = "HEHEL_CODIGO" },
    @{ nombre = "HECON_CONO";         orden = "HECON_CODIGO" },
    @{ nombre = "HEEXT_EXTRA";        orden = "HEEXT_CODIGO" },
    @{ nombre = "HEPED_PEDIDO";       orden = "HEPED_CODIGO" },
    @{ nombre = "HEPXE_PEDIDO_EXTRA"; orden = "HEPED_CODIGO, HEEXT_CODIGO" },
    @{ nombre = "HEFOT_FOTOGRAFIA";   orden = "HEFOT_CODIGO" },
    @{ nombre = "HEEVE_EVENTO";       orden = "HEEVE_CODIGO" },
    @{ nombre = "XESIS_SISTE";        orden = "XESIS_CODIGO" },
    @{ nombre = "XEPER_PERFI";        orden = "XEPER_CODIGO" },
    @{ nombre = "XEOPC_OPCIO";        orden = "XEOPC_CODIGO" },
    @{ nombre = "XEOXP_OPCPE";        orden = "XEPER_CODIGO, XEOPC_CODIGO" },
    @{ nombre = "XEUXP_USUPE";        orden = "HECUE_USUARI, XEPER_CODIGO" }
)

# tipo por columna: T = texto (N'...'), C = char (N'...' con RTRIM), N = numérico, B = bit, F = fecha
$tipos = @{
    "HECLI_CLIENTE"      = @{ HECLI_CODIGO="N"; HECLI_NOMBRE="T"; HECLI_APELLI="T"; HECLI_CORREO="T"; HECLI_CEDULA="T"; HECLI_FECREG="F" }
    "HECUE_CUENTA"       = @{ HECUE_CODIGO="N"; HECLI_CODIGO="N"; HECUE_USUARI="T"; HECUE_HASH="T"; HECUE_ACTIVO="B" }
    "HEHEL_HELADO"       = @{ HEHEL_CODIGO="N"; HEHEL_CODREF="T"; HEHEL_NOMBRE="T"; HEHEL_IMAGEN="T"; HEHEL_ACTIVO="B" }
    "HECON_CONO"         = @{ HECON_CODIGO="N"; HECON_CODREF="T"; HECON_NOMBRE="T"; HECON_IMAGEN="T"; HECON_ACTIVO="B" }
    "HEEXT_EXTRA"        = @{ HEEXT_CODIGO="N"; HEEXT_CODREF="T"; HEEXT_NOMBRE="T"; HEEXT_IMAGEN="T"; HEEXT_ACTIVO="B" }
    "HEPED_PEDIDO"       = @{ HEPED_CODIGO="N"; HECLI_CODIGO="N"; HEHEL_CODIGO="N"; HECON_CODIGO="N"; HEPED_FECCON="F"; HEPED_OBSERV="T" }
    "HEPXE_PEDIDO_EXTRA" = @{ HEEXT_CODIGO="N"; HEPED_CODIGO="N"; HEPXE_FECREG="F" }
    "HEFOT_FOTOGRAFIA"   = @{ HEFOT_CODIGO="N"; HEPED_CODIGO="N"; HEFOT_NOMALM="T"; HEFOT_RUTA="T"; HEFOT_MIME="T"; HEFOT_TAMBYT="N"; HEFOT_FECCAR="F" }
    "HEEVE_EVENTO"       = @{ HEEVE_CODIGO="N"; HEPED_CODIGO="N"; HEEVE_TIPO="T"; HEEVE_DESCRI="T"; HEEVE_FECEVE="F" }
    "XESIS_SISTE"        = @{ XESIS_CODIGO="C"; XESIS_DESCRI="T" }
    "XEPER_PERFI"        = @{ XEPER_CODIGO="C"; XEPER_DESCRI="T"; XEPER_OBSER="T" }
    "XEOPC_OPCIO"        = @{ XEOPC_CODIGO="C"; XESIS_CODIGO="C"; XEOPC_DESCRI="T" }
    "XEOXP_OPCPE"        = @{ XEOPC_CODIGO="C"; XEPER_CODIGO="C"; XEOXP_FECASI="F"; XEOXP_FECRET="F" }
    "XEUXP_USUPE"        = @{ HECUE_USUARI="T"; XEPER_CODIGO="C"; XEUXP_FECASI="F"; XEUXP_FECRET="F" }
}

# Construye el SQL que genera los INSERT de una tabla
function SqlGenerador($tabla, $orden) {
    $tiposTabla = $tipos[$tabla]
    $cols = ($tiposTabla.Keys | Sort-Object) -join ", "
    $partes = @()
    foreach ($col in ($tiposTabla.Keys | Sort-Object)) {
        $tipo = $tiposTabla[$col]
        switch ($tipo) {
            "T" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(CAST($col AS NVARCHAR(MAX)), '''', '''''') + '''' END" }
            "C" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(RTRIM(CAST($col AS NVARCHAR(MAX))), '''', '''''') + '''' END" }
            "N" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' ELSE CAST($col AS VARCHAR(30)) END" }
            "B" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' WHEN $col = 1 THEN '1' ELSE '0' END" }
            "F" { $partes += "CASE WHEN $col IS NULL THEN 'NULL' ELSE '''' + CONVERT(VARCHAR(23), $col, 121) + '''' END" }
        }
    }
    return "SELECT 'INSERT INTO dbo.$tabla ($cols) VALUES (' + " + ($partes -join " + ', ' + ") + " + ');' FROM dbo.$tabla ORDER BY $orden"
}
$dump = New-Object System.Text.StringBuilder
$dumpPath = (Resolve-Path ".\").Path

# --- 1. Cabecera + DDL desde el script 01 (sin el CREATE DATABASE duplicado no hay problema) ---
[void]$dump.AppendLine("/*==============================================================*/")
[void]$dump.AppendLine("/* SIHM - Heladería Master Monster (GR02)                       */")
[void]$dump.AppendLine("/* SIHM_GR02_dump_completo_sqlserver.sql                        */")
[void]$dump.AppendLine("/*                                                              */")
[void]$dump.AppendLine("/* Script ÚNICO de instalación/actualización de la base         */")
[void]$dump.AppendLine("/* sihm_gr02: DDL completo + datos del aplicativo WebMonster.   */")
[void]$dump.AppendLine("/*                                                              */")
[void]$dump.AppendLine("/* ADVERTENCIA: recrea las tablas y reinicia los datos          */")
[void]$dump.AppendLine("/* (DROP + CREATE + INSERT).                                    */")
[void]$dump.AppendLine("/*==============================================================*/")
[void]$dump.AppendLine("")
[IO.File]::WriteAllText($outFile, $dump.ToString(), (New-Object Text.UTF8Encoding $true))

# Extraer el DDL del script 01 (desde el USE hasta el final del ALTER de XESIS)
$ddl = Get-Content "04. PROTOTIPO\HELI_MONSTER_DOTNET_GR02\database\01_ddl_heladeria_sqlserver.sql" -Raw -Encoding UTF8
$inicio = $ddl.IndexOf("USE sihm_gr02;")
Add-Content -Path $outFile -Value $ddl.Substring($inicio) -Encoding UTF8
Add-Content -Path $outFile -Value "`r`n/*==============================================================*/`r`n/* DATOS generados desde la base viva                           */`r`n/*==============================================================*/" -Encoding UTF8

# --- 2. INSERTs generados en el servidor ---
foreach ($t in $tablas) {
    $tabla = $t.nombre
    Add-Content -Path $outFile -Value "`r`n/* ---------------- $tabla ---------------- */" -Encoding UTF8
    $sql = SqlGenerador $tabla $t.orden
    # -y 0: ancho de columna ilimitado (evita que sqlcmd trunque los INSERT largos)
    $salida = & $sqlcmd -S localhost -E -d sihm_gr02 -f 65001 -C -y 0 -Q "SET NOCOUNT ON; $sql" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Error generando INSERTs de $tabla" }
    $inserts = @($salida | Where-Object { $_ -match '^INSERT INTO' } | ForEach-Object { $_.TrimEnd() })
    if ($inserts.Count -eq 0) {
        Write-Warning "La tabla $tabla devolvio 0 filas: revise que la base tenga datos antes de generar el dump."
    }
    Add-Content -Path $outFile -Value ($inserts -join "`r`n") -Encoding UTF8
    Add-Content -Path $outFile -Value "GO" -Encoding UTF8
}

Add-Content -Path $outFile -Value "`r`nGO`r`n/*==============================================================*/`r`n/* FIN DEL DUMP - Verificación de conteos                       */`r`n/*==============================================================*/`r`n" -Encoding UTF8
Add-Content -Path $outFile -Value @"

USE sihm_gr02;
GO
SELECT 'HECLI_CLIENTE' T, COUNT(*) N FROM dbo.HECLI_CLIENTE
UNION ALL SELECT 'HECUE_CUENTA', COUNT(*) FROM dbo.HECUE_CUENTA
UNION ALL SELECT 'HEHEL_HELADO', COUNT(*) FROM dbo.HEHEL_HELADO
UNION ALL SELECT 'HECON_CONO', COUNT(*) FROM dbo.HECON_CONO
UNION ALL SELECT 'HEEXT_EXTRA', COUNT(*) FROM dbo.HEEXT_EXTRA
UNION ALL SELECT 'HEPED_PEDIDO', COUNT(*) FROM dbo.HEPED_PEDIDO
UNION ALL SELECT 'HEPXE_PEDIDO_EXTRA', COUNT(*) FROM dbo.HEPXE_PEDIDO_EXTRA
UNION ALL SELECT 'HEFOT_FOTOGRAFIA', COUNT(*) FROM dbo.HEFOT_FOTOGRAFIA
UNION ALL SELECT 'HEEVE_EVENTO', COUNT(*) FROM dbo.HEEVE_EVENTO
UNION ALL SELECT 'XESIS_SISTE', COUNT(*) FROM dbo.XESIS_SISTE
UNION ALL SELECT 'XEPER_PERFI', COUNT(*) FROM dbo.XEPER_PERFI
UNION ALL SELECT 'XEOPC_OPCIO', COUNT(*) FROM dbo.XEOPC_OPCIO
UNION ALL SELECT 'XEOXP_OPCPE', COUNT(*) FROM dbo.XEOXP_OPCPE
UNION ALL SELECT 'XEUXP_USUPE', COUNT(*) FROM dbo.XEUXP_USUPE;
GO
"@ -Encoding UTF8

# --- 3. Normalizar finales de línea a CRLF (Windows/SSMS) ---
$texto = [IO.File]::ReadAllText((Resolve-Path $outFile).Path)
$texto = $texto -replace "`r`n", "`n"
$texto = $texto -replace "`n", "`r`n"
[IO.File]::WriteAllText((Resolve-Path $outFile).Path, $texto, (New-Object Text.UTF8Encoding $true))

"DUMP generado: $outFile"
"Lineas: $((Get-Content $outFile | Measure-Object -Line).Lines)"
