powershell -ExecutionPolicy Bypass -File "04. PROTOTIPO\HELI_MONSTER_DOTNET_GR02\pruebas\generar_dump.ps1"
"--- Comprobacion de comillas impares (debe salir vacio):"
$i = 0
Get-Content "03. BDD\04. DUMP\SIHM_GR02_dump_completo_sqlserver.sql" | ForEach-Object {
    $i++
    if (($_.Trim() -ne 'GO') -and ($_.Trim().Length -gt 0) -and ($_ -notmatch '^\s*/\*') -and ($_ -notmatch '\*/\s*$')) {
        $q = ([regex]::Matches($_, "'")).Count
        if ($q % 2 -eq 1) { "IMPAR linea ${i}: " + $_.Substring(0, [Math]::Min(120, $_.Length)) }
    }
} | Select-Object -First 5
"--- Re-aplicando el dump:"
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"
& $sqlcmd -S localhost -E -d master -f 65001 -C -i "03. BDD\04. DUMP\SIHM_GR02_dump_completo_sqlserver.sql" 2>&1 | Select-String -Pattern "Msg" | Select-Object -First 3
"--- Conteos:"
& $sqlcmd -S localhost -E -d sihm_gr02 -f 65001 -C -Q "SELECT (SELECT COUNT(*) FROM dbo.HECLI_CLIENTE) CLI, (SELECT COUNT(*) FROM dbo.HECUE_CUENTA) CUE, (SELECT COUNT(*) FROM dbo.HEHEL_HELADO) HEL, (SELECT COUNT(*) FROM dbo.HECON_CONO) CON, (SELECT COUNT(*) FROM dbo.HEEXT_EXTRA) EXT, (SELECT COUNT(*) FROM dbo.HEPED_PEDIDO) PED, (SELECT COUNT(*) FROM dbo.HEPXE_PEDIDO_EXTRA) PEX, (SELECT COUNT(*) FROM dbo.HEEVE_EVENTO) EVE, (SELECT COUNT(*) FROM dbo.XESIS_SISTE) SIS, (SELECT COUNT(*) FROM dbo.XEPER_PERFI) PER, (SELECT COUNT(*) FROM dbo.XEOPC_OPCIO) OPC, (SELECT COUNT(*) FROM dbo.XEOXP_OPCPE) OXP, (SELECT COUNT(*) FROM dbo.XEUXP_USUPE) UXP;" 2>&1
