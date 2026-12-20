$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$doc = $w.Documents.Open($docPath)

# ============ PASADA 1: reemplazos globales de identificadores ============
$globales = @(
    @("SIGH GR02", "SIHM GR02"),
    @("SIGH_GR02", "SIHM_GR02"),
    @("SIGH", "SIHM"),
    @("sigh_gr02", "sihm_gr02"),
    @("SighGrab02", "HelMonster"),
    @("WebConMVCDotnet", "WebMonster"),
    @("Gr1.MonsterUniversity.login", "WebMonster"),
    @("Monster University", "Heladería Master Monster"),
    @("Sistema de Matrículas", "Sistema Integral de Heladería"),
    @("matrículas universitarias", "pedidos de la heladería"),
    @("proceso de matriculación", "registro de pedidos"),
    @("proceso de matriculación universitaria", "registro de pedidos"),
    @("bd_sys", "sihm_gr02"),
    @("MySQL", "SQL Server"),
    @("Entity Framework", "ADO.NET"),
    @("PEDEP_DEPAR", "HEHEL_HELADO"),
    @("PEDEP", "HEHEL"),
    @("PECAR_CARGO", "HECON_CONO"),
    @("PECAR", "HECON"),
    @("PEPER_PERSO", "HECLI_CLIENTE"),
    @("PEPER", "HECLI"),
    @("PEACA_ACADE", "HEFOT_FOTOGRAFIA"),
    @("PEACA", "HEFOT"),
    @("PEFAM_FAMIL", "HECUE_CUENTA"),
    @("PEFAM", "HECUE"),
    @("PEGEN_GENERO", "XESIS_SISTE"),
    @("PEGEN", "XESIS"),
    @("PEESC_ESTCIV", "XEOPC_OPCIO"),
    @("PEESC", "XEOPC"),
    @("XEUSU_USUAR", "HECUE_CUENTA"),
    @("XEUSU_PASWD", "HECUE_USUARI"),
    @("XEUSU_LOGIN", "HECUE_CUENTA"),
    @("XEUSU", "HECUE"),
    @("XEEST_ESTAD", "HECUE_CUENTA"),
    @("JasperReports", "vistas Razor de impresión"),
    @("Crystal Reports", "vistas Razor de impresión"),
    @("FastReport", "vistas Razor de impresión"),
    @(".frx", ".cshtml de impresión"),
    @("DEPARTAMENTO", "HEHEL_HELADO"),
    @("Departamento", "Helado"),
    @("departamento", "helado"),
    @("Departamentos", "Helados"),
    @("departamentos", "helados"),
    @("CARGO", "HECON_CONO"),
    @("Cargo", "Cono"),
    @("cargo", "cono"),
    @("Cargos", "Conos"),
    @("cargos", "conos"),
    @("Empleado", "Cliente"),
    @("empleado", "cliente"),
    @("Empleados", "Clientes"),
    @("empleados", "clientes")
)

foreach ($par in $globales) {
    $buscar = $par[0]
    $reemplazo = $par[1]
    $rango = $doc.Content
    $buscarObj = $rango.Find
    $buscarObj.ClearFormatting()
    $buscarObj.Text = $buscar
    $buscarObj.Replacement.Text = $reemplazo
    $buscarObj.Forward = $true
    $buscarObj.Wrap = 1
    $buscarObj.MatchCase = $false
    $buscarObj.MatchWholeWord = $false
    $buscarObj.MatchWildcards = $false
    [void]$buscarObj.Execute($buscar, $false, $false, $false, $false, $false, $true, 1, $false, $reemplazo, 2)
}
"W1: reemplazos globales aplicados"
$doc.Save()
[IO.File]::WriteAllText("$env:TEMP\opencode\paso1_ok.txt", "ok")
$doc.Close($true)
$w.Quit()
