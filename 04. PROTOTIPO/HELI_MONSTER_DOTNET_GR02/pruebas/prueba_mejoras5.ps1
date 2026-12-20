# Prueba de: botones Asignar/Retirar todas + mensaje con el usuario generado
$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http

function SesionNueva {
    $h = New-Object System.Net.Http.HttpClientHandler
    $h.UseCookies = $true
    $h.CookieContainer = New-Object System.Net.CookieContainer
    $cl = New-Object System.Net.Http.HttpClient($h)
    $cl.Timeout = [TimeSpan]::FromSeconds(40)
    return $cl
}
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"

# ===== Registro muestra el usuario generado =====
$c = SesionNueva
$reg = $c.GetAsync("$base/Account/Registro").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($reg, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('Andrea'), 'txtNombre')
$f.Add([System.Net.Http.StringContent]::new('Molina'), 'txtApellido')
$f.Add([System.Net.Http.StringContent]::new('andrea@correo.com'), 'txtCorreo')
$f.Add([System.Net.Http.StringContent]::new(''), 'txtDocumento')
$f.Add([System.Net.Http.StringContent]::new(''), 'fotoPerfil')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword2')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
$post = $c.PostAsync("$base/Account/Registro", $f).Result
"POST Registro: $([int]$post.StatusCode) -> $($post.Headers.Location)"
$resp = $post.Content.ReadAsStringAsync().Result
"Pagina de exito con usuario generado: " + ($resp -match 'anmolina')
"Pagina dice 'usuario de acceso es': " + ($resp -match 'usuario de acceso')

# ===== Asignar/Retirar todas =====
$cAdmin = SesionNueva
$l = $cAdmin.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$ta = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$fa = New-Object System.Net.Http.MultipartFormDataContent
$fa.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$fa.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$fa.Add([System.Net.Http.StringContent]::new($ta), '__RequestVerificationToken')
[void]$cAdmin.PostAsync("$base/Account/Index", $fa).Result

$ap = $cAdmin.GetAsync("$base/AsignarPerfil").Result.Content.ReadAsStringAsync().Result
"Vista tiene boton Asignar todas: " + ($ap -match 'btnAsignarTodas')
"Vista tiene boton Retirar todas: " + ($ap -match 'btnRetirarTodas')
$usuSesion = [regex]::Match($ap, 'var usuarioActual = "([^"]*)"').Groups[1].Value
"Usuario en sesion embebido: '$usuSesion' (esperado admin)"

# Simular 'Asignar todas' del perfil VENDE: mover vende1 y admin a asignados
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new('VENDE'), 'idPerfil')
$f2.Add([System.Net.Http.StringContent]::new('vende1,admin'), 'add')
$f2.Add([System.Net.Http.StringContent]::new(''), 'remove')
$tk = [regex]::Match($ap, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
$r2 = $cAdmin.PostAsync("$base/AsignarPerfil/Guardar", $f2).Result
"Asignar todas (VENDE): $([int]$r2.StatusCode) " + $r2.Content.ReadAsStringAsync().Result

# Verificar estado tras asignar todas (retirar todas debe excluir al admin)
$f3 = New-Object System.Net.Http.MultipartFormDataContent
$f3.Add([System.Net.Http.StringContent]::new('VENDE'), 'idPerfil')
$f3.Add([System.Net.Http.StringContent]::new(''), 'add')
$f3.Add([System.Net.Http.StringContent]::new('vende1'), 'remove')
$f3.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
$r3 = $cAdmin.PostAsync("$base/AsignarPerfil/Guardar", $f3).Result
"Retirar todas (sin admin): $([int]$r3.StatusCode) " + $r3.Content.ReadAsStringAsync().Result

# El admin intenta quitarse su propio perfil via Guardar -> rechazado
$f4 = New-Object System.Net.Http.MultipartFormDataContent
$f4.Add([System.Net.Http.StringContent]::new('VENDE'), 'idPerfil')
$f4.Add([System.Net.Http.StringContent]::new(''), 'add')
$f4.Add([System.Net.Http.StringContent]::new('admin'), 'remove')
$f4.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
$r4 = $cAdmin.PostAsync("$base/AsignarPerfil/Guardar", $f4).Result
"Auto-bloqueo rechazado: " + ($r4.Content.ReadAsStringAsync().Result -match 'auto-bloqueo')

# Restaurar: admin y vende1 a sus perfiles originales
$f5 = New-Object System.Net.Http.MultipartFormDataContent
$f5.Add([System.Net.Http.StringContent]::new('VENDE'), 'idPerfil')
$f5.Add([System.Net.Http.StringContent]::new('vende1'), 'add')
$f5.Add([System.Net.Http.StringContent]::new('admin'), 'remove')
$f5.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
[void]$cAdmin.PostAsync("$base/AsignarPerfil/Guardar", $f5).Result
$chk = & $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET NOCOUNT ON; SELECT u.HECUE_USUARI, up.XEPER_CODIGO FROM XEUXP_USUPE up INNER JOIN HECUE_CUENTA u ON u.HECUE_USUARI = up.HECUE_USUARI WHERE up.XEUXP_FECRET IS NULL ORDER BY u.HECUE_USUARI" -h -1 2>$null
$chk
