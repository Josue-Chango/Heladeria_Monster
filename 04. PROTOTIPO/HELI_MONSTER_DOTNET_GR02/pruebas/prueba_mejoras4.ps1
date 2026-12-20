# Prueba de los items 26-30 de Mejoras.md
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

$c = SesionNueva
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result

# ===== 26: código de perfil de 5 letras =====
$p = $c.GetAsync("$base/Perfil/Nuevo").Result.Content.ReadAsStringAsync().Result
$t2 = [regex]::Match($p, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new(''), 'txtCodigo')
$f2.Add([System.Net.Http.StringContent]::new('Repartidor de zona'), 'txtDescripcion')
$f2.Add([System.Net.Http.StringContent]::new(''), 'txtObservaciones')
$f2.Add([System.Net.Http.StringContent]::new(''), 'codigoOriginal')
$f2.Add([System.Net.Http.StringContent]::new($t2), '__RequestVerificationToken')
$rp2 = $c.PostAsync("$base/Perfil/Guardar", $f2).Result.Content.ReadAsStringAsync().Result
$cod = ([regex]::Match($rp2, 'Perfil ([A-Z]{5}) creado correctamente')).Groups[1].Value
"Código generado de 5 letras: '$cod' (esperado REPA): " + ($cod -eq 'REPA')

# limpiar el perfil de prueba
$t3 = [regex]::Match($rp2, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f3 = New-Object System.Net.Http.MultipartFormDataContent
$f3.Add([System.Net.Http.StringContent]::new($cod), 'codigo')
$f3.Add([System.Net.Http.StringContent]::new($t3), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Perfil/Eliminar", $f3).Result

# ===== 27: treeview con categorías en Opciones de perfil =====
$gd = $c.GetAsync("$base/MenuDinamico").Result
"GET /MenuDinamico: $([int]$gd.StatusCode)"
$arb = $c.GetAsync("$base/MenuDinamico/ObtenerArbol?idPerfil=ADMIN").Result.Content.ReadAsStringAsync().Result
"JSON incluye seccion: " + ($arb -match '"seccion":"Administraci|seccion":"Procesos"|seccion":"Reportes"')

# ===== 29: registro con foto de perfil opcional =====
$cReg = SesionNueva
$reg = $cReg.GetAsync("$base/Account/Registro").Result.Content.ReadAsStringAsync().Result
"Registro tiene input de foto: " + ($reg -match 'name="fotoPerfil"')
$pngB64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
$pngContent = New-Object System.Net.Http.ByteArrayContent(, [Convert]::FromBase64String($pngB64))
$pngContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("image/png")
$t4 = [regex]::Match($reg, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f4 = New-Object System.Net.Http.MultipartFormDataContent
$f4.Add([System.Net.Http.StringContent]::new('Lucia'), 'txtNombre')
$f4.Add([System.Net.Http.StringContent]::new('Fernandez'), 'txtApellido')
$f4.Add([System.Net.Http.StringContent]::new('lucia@correo.com'), 'txtCorreo')
$f4.Add([System.Net.Http.StringContent]::new(''), 'txtDocumento')
$f4.Add($pngContent, 'fotoPerfil', 'lucia.png')
$f4.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f4.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword2')
$f4.Add([System.Net.Http.StringContent]::new($t4), '__RequestVerificationToken')
$post4 = $cReg.PostAsync("$base/Account/Registro", $f4).Result
$resp4 = $post4.Content.ReadAsStringAsync().Result
"Registro con foto -> Bienvenida: " + ($resp4 -match 'Hola')
$usu = & $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET NOCOUNT ON; SELECT cl.HECLI_FOTO FROM HECLI_CLIENTE cl WHERE cl.HECLI_NOMBRE='Lucia'" -h -1 2>$null
$foto = ($usu | Where-Object { $_.Trim() -ne '' } | Select-Object -First 1).Trim()
"Foto guardada en BD: $foto"
if ($foto) {
    $rF = $cReg.GetAsync("$base/resources/$foto").Result
    "Foto servida: $([int]$rF.StatusCode)"
}

# ===== 30: Mi cuenta =====
$rMC = $cReg.GetAsync("$base/Account/MiCuenta").Result
"GET /Account/MiCuenta: $([int]$rMC.StatusCode)"
$mc = $rMC.Content.ReadAsStringAsync().Result
"MiCuenta muestra foto: " + ($mc -match $foto.Replace('\','\\'))
"MiCuenta muestra Lucia: " + ($mc -match 'Lucia')
# actualizar correo
$t5 = [regex]::Match($mc, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f5 = New-Object System.Net.Http.MultipartFormDataContent
$f5.Add([System.Net.Http.StringContent]::new('Lucia'), 'txtNombre')
$f5.Add([System.Net.Http.StringContent]::new('Fernandez'), 'txtApellido')
$f5.Add([System.Net.Http.StringContent]::new('lucia.nueva@correo.com'), 'txtCorreo')
$f5.Add([System.Net.Http.StringContent]::new(''), 'txtDocumento')
$f5.Add([System.Net.Http.StringContent]::new(''), 'txtPasswordNueva')
$f5.Add([System.Net.Http.StringContent]::new(''), 'txtPasswordConfirmar')
$f5.Add([System.Net.Http.StringContent]::new($t5), '__RequestVerificationToken')
[void]$cReg.PostAsync("$base/Account/ActualizarMiCuenta", $f5).Result
$cor = & $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET NOCOUNT ON; SELECT cl.HECLI_CORREO FROM HECLI_CLIENTE cl WHERE cl.HECLI_NOMBRE='Lucia'" -h -1 2>$null
"Correo actualizado: " + ((($cor | Select-Object -First 1).Trim()) -eq 'lucia.nueva@correo.com')

# ===== 28: resumen con imagen a la derecha =====
$res = $c.GetAsync("$base/Pedido/Resumen?codigo=2").Result.Content.ReadAsStringAsync().Result
"Resumen con resumen-con-imagen: " + ($res -match 'resumen-con-imagen')
"Resumen con imagen-monster: " + ($res -match 'imagen-monster')

# limpiar el cliente de prueba Lucia
& $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON; DELETE FROM XEUXP_USUPE WHERE HECUE_USUARI IN (SELECT HECUE_USUARI FROM HECUE_CUENTA WHERE HECLI_CODIGO IN (SELECT HECLI_CODIGO FROM HECLI_CLIENTE WHERE HECLI_NOMBRE='Lucia')); DELETE FROM HECUE_CUENTA WHERE HECLI_CODIGO IN (SELECT HECLI_CODIGO FROM HECLI_CLIENTE WHERE HECLI_NOMBRE='Lucia'); DELETE FROM HECLI_CLIENTE WHERE HECLI_NOMBRE='Lucia';" | Out-Null
"cliente Lucia eliminado"
