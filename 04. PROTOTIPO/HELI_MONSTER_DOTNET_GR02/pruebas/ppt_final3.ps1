$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$pptPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx").Path
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Open($pptPath, $false, $false, $false)
$globales = @(
    @("CuentaPerfilRepository", "UsuarioPerfilRepository"),
    @("código de persona (HECLI_CODIGO).", "verificado contra el hash PBKDF2 de la contraseña."),
    @("La misma contraseña en HECUE_CUENTA.", "La contraseña se verifica contra el hash PBKDF2 con sal."),
    @("Pestaña «Cuenta de Cuenta»", "Pestaña «Cuenta de usuario»"),
    @("Exige la opción 002 del Menú Dinámico.", "Exige la opción 007 del menú."),
    @("Contraseña 6-16, letras y números, única.", "Contraseña 8-64, hash PBKDF2 con sal."),
    @("Eliminar empleado borra también su cuenta.", "Mi cuenta: el propio cliente edita sus datos y foto."),
    @("sMensaje con el usuario generado", "Mensaje con el usuario generado"),
    @("El módulo lista, mueve y guarda cuentas por perfil, con búsqueda, paginación y un único perfil activo por cuenta.", "El módulo lista, mueve y guarda cuentas por perfil en tiempo real, con búsqueda, paginación, asignación y retiro masivo y un único perfil activo por cuenta."),
    @("PESTAÑA Y LOGIN POR USUARIO", "REGISTRO Y EDICIÓN DE CUENTA")
)
function ProcesarShape($shape) {
    if ($shape.Type -eq 6) {
        for ($gi = 1; $gi -le $shape.GroupItems.Count; $gi++) { ProcesarShape $shape.GroupItems.Item($gi) }
        return
    }
    if ($shape.HasTextFrame -and $shape.TextFrame.HasText) {
        $tr = $shape.TextFrame.TextRange
        $nuevo = $tr.Text
        foreach ($g in $globales) { $nuevo = $nuevo.Replace($g[0], $g[1]) }
        if ($nuevo -ne $tr.Text) { $tr.Text = $nuevo }
    }
    if ($shape.HasTable) {
        $tbl = $shape.Table
        for ($f = 1; $f -le $tbl.Rows.Count; $f++) {
            for ($col = 1; $col -le $tbl.Columns.Count; $col++) {
                $celda = $tbl.Cell($f, $col)
                if (-not $celda.Shape.HasTextFrame) { continue }
                $tr = $celda.Shape.TextFrame.TextRange
                $nuevo = $tr.Text
                foreach ($g in $globales) { $nuevo = $nuevo.Replace($g[0], $g[1]) }
                if ($nuevo -ne $tr.Text) { $tr.Text = $nuevo }
            }
        }
    }
}
for ($s = 1; $s -le $pres.Slides.Count; $s++) {
    foreach ($shape in $pres.Slides.Item($s).Shapes) { ProcesarShape $shape }
}
$pres.Save()
$pres.Close()
$pp.Quit()
"PASE FINAL 3 OK"
