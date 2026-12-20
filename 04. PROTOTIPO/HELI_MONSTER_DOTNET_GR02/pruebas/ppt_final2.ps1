$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$pptPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.pptx").Path
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Open($pptPath, $false, $false, $false)

# Reemplazos por ORDEN DEL DECK (10=Cuentas I, 11=Cuentas II, 12=Conclusiones, 13=Recomendaciones, 14=Bibliografia)
$globales = @(
    @("CuentaPerfilRepository", "UsuarioPerfilRepository"),
    @("del cuenta", "de la cuenta"),
    @("del cuenta de acceso", "del usuario de acceso"),
    @("Cuenta de acceso", "Usuario de acceso"),
    @("c��digo de persona (HECLI_CODIGO)", "hash PBKDF2 con sal almacenado"),
    @("La misma contrase��a en HECUE_CUENTA.", "La contrase�a se verifica contra el hash PBKDF2 de HECUE_CUENTA."),
    @("Cuenta generado", "Usuario generado"),
    @("Iniciales de los nombres + primer apellido.", "Dos primeras letras del nombre + apellido."),
    @("Script 11_login_cuentas_sqlserver.sql.", "Crea cliente, cuenta y perfil por defecto en una transacci�n."),
    @("FK a HECUE_CUENTA con borrado en cascada.", "Foto de perfil opcional (GuardadorFotos)."),
    @("nico por cuenta (clave alternativa de login).", "Mensaje con el usuario generado tras confirmar."),
    @("Iniciales + apellido", "2 letras + apellido"),
    @("Login dual", "Registro propio"),
    @("Tabla HECUE_CUENTA", "Registro desde el login"),
    @("4.6 CUENTAS DE USUARIO (I)", "4.6 REGISTRO DE CUENTAS (I)"),
    @("4.7 CUENTAS DE USUARIO (II)", "4.7 MI CUENTA (II)"),
    @("Pesta��a ��Cuenta de Cuenta��", "Pesta�a �Cuenta de usuario�"),
    @("En el Tab Page de Empleados.", "En el Tab Page de Clientes."),
    @("Exige la opci��n 002 del Menǧ Dinǭmico.", "Exige la opci�n 007 del men�."),
    @("Re-crea la fila conservando estado y firma.", "Actualiza el hash PBKDF2 conservando el usuario."),
    @("Traslada los perfiles con sus fechas.", "Conserva el perfil activo asignado."),
    @("El cuenta de acceso no cambia.", "El usuario de acceso no cambia."),
    @("Perfil USUARIO por defecto", "Perfil CLIENTE por defecto"),
    @("Contrase��a 6-16, letras y nǧmeros, ǧnica.", "Contrase�a 8-64, hash PBKDF2 con sal."),
    @("Eliminar empleado borra tambiǸn su cuenta.", "Mi cuenta: el propio cliente edita sus datos y foto."),
    @("conecta las listas AJAX de la vista Razor con SQL Server mediante ADO.NET en IIS Express.", "conecta las dos tablas de la vista Razor con SQL Server mediante ADO.NET, aplicando cada movimiento en tiempo real."),
    @("El m��dulo lista, mueve y guarda cuentas por perfil, con bǧsqueda, paginaci��n y un ǧnico perfil activo por cuenta.", "El m�dulo lista, mueve y guarda cuentas por perfil en tiempo real, con b�squeda, paginaci�n, asignaci�n y retiro masivo, y un �nico perfil activo por cuenta."),
    @("ampliar las pruebas del guardado y documentar", "ampliar las pruebas del guardado en tiempo real y documentar"),
    @("PESTA��A Y LOGIN POR USUARIO", "REGISTRO Y EDICI�N DE CUENTA")
)

function ProcesarShape($shape, $idx) {
    if ($shape.Type -eq 6) {
        for ($gi = 1; $gi -le $shape.GroupItems.Count; $gi++) { ProcesarShape $shape.GroupItems.Item($gi) $idx }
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
    if ($s -lt 10) { continue }
    foreach ($shape in $pres.Slides.Item($s).Shapes) { ProcesarShape $shape $s }
}
$pres.Save()
$pres.Close()
$pp.Quit()
"PASE FINAL 2 OK"
