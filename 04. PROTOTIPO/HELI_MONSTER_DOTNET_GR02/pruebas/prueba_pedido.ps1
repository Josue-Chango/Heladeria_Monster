# Flujo completo: login cliente1 -> POST Confirmar (multipart con foto) -> resumen (con redirección automática)
$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http

$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

function GET-String($url) {
    $t = $c.GetAsync("$base$url").Result
    return @{ status = [int]$t.StatusCode; texto = $t.Content.ReadAsStringAsync().Result }
}

# 1. Login
$login = GET-String "/Account/Index"
$token = [regex]::Match($login.texto, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$form = New-Object System.Net.Http.MultipartFormDataContent
$form.Add([System.Net.Http.StringContent]::new("cliente1"), "txtUsuario")
$form.Add([System.Net.Http.StringContent]::new("Cliente123"), "txtPassword")
$form.Add([System.Net.Http.StringContent]::new($token), "__RequestVerificationToken")
[void]$c.PostAsync("$base/Account/Index", $form).Result
$respLogin = GET-String "/Bienvenida"
"LOGIN -> Bienvenida Hola: " + ($respLogin.texto -match "Hola")

# 2. GET /Pedido
$pedido = GET-String "/Pedido"
$tokenPedido = [regex]::Match($pedido.texto, 'name="tokenPedido"[^>]*value="([a-f0-9]+)"').Groups[1].Value
$csrf = [regex]::Match($pedido.texto, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
"TOKEN PEDIDO: " + ($(if ($tokenPedido) { "ok" } else { "NO" }))

# 3. POST /Pedido/Confirmar con foto JPEG 1x1 válida
$fotoB64 = "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPDs0NDT/wAALCAABAAEBAREA/8QAFAABAAAAAAAAAAAAAAAAAAAACf/EABQQAQAAAAAAAAAAAAAAAAAAAAD/2gAIAQEAAD8AVN//2Q=="
$fotoBytes = [Convert]::FromBase64String($fotoB64)
$fotoContent = New-Object System.Net.Http.ByteArrayContent(, $fotoBytes)
$fotoContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("image/jpeg")

$formPedido = New-Object System.Net.Http.MultipartFormDataContent
$formPedido.Add([System.Net.Http.StringContent]::new("Juan"), "txtNombre")
$formPedido.Add([System.Net.Http.StringContent]::new("Calero"), "txtApellido")
$formPedido.Add([System.Net.Http.StringContent]::new("cliente1@heladeriamonster.com"), "txtCorreo")
$formPedido.Add([System.Net.Http.StringContent]::new("0923456789"), "txtCedula")
$formPedido.Add([System.Net.Http.StringContent]::new("2"), "cmbHelado")
$formPedido.Add([System.Net.Http.StringContent]::new("1"), "cmbCono")
$formPedido.Add([System.Net.Http.StringContent]::new("2,3"), "chkExtras")
$formPedido.Add([System.Net.Http.StringContent]::new("Prueba de confirmacion"), "txtObservaciones")
$formPedido.Add([System.Net.Http.StringContent]::new($tokenPedido), "tokenPedido")
$formPedido.Add([System.Net.Http.StringContent]::new($csrf), "__RequestVerificationToken")
$formPedido.Add($fotoContent, "fotoPerfil", "foto.jpg")

$postPedido = $c.PostAsync("$base/Pedido/Confirmar", $formPedido).Result
$resumen = $postPedido.Content.ReadAsStringAsync().Result
"POST Confirmar -> resumen: " + ($resumen -match "Resumen del pedido")
"Contiene Juan Calero: " + ($resumen -match "Juan Calero")
"Contiene Menta: " + ($resumen -match "Menta")
"Contiene Vainilla: " + ($resumen -match "Vainilla")
"Contiene extras Pasas y Grageas: " + (($resumen -match "Pasas") -and ($resumen -match "Grageas"))
"Contiene foto FOTO_: " + ($resumen -match "fotos_clientes/FOTO_")
"Contiene observaciones: " + ($resumen -match "Prueba de confirmacion")

# 4. Recargar el resumen (GET)
$tras = GET-String "/Pedido/MisPedidos"
"MIS PEDIDOS: $($tras.status) - contiene HEP-: " + ($tras.texto -match "HEP-")

# 5. Doble envío con el MISMO token: debe bloquearse
$formDoble = New-Object System.Net.Http.MultipartFormDataContent
$formDoble.Add([System.Net.Http.StringContent]::new("Juan"), "txtNombre")
$formDoble.Add([System.Net.Http.StringContent]::new("Calero"), "txtApellido")
$formDoble.Add([System.Net.Http.StringContent]::new("cliente1@heladeriamonster.com"), "txtCorreo")
$formDoble.Add([System.Net.Http.StringContent]::new("0923456789"), "txtCedula")
$formDoble.Add([System.Net.Http.StringContent]::new("2"), "cmbHelado")
$formDoble.Add([System.Net.Http.StringContent]::new("1"), "cmbCono")
$formDoble.Add([System.Net.Http.StringContent]::new(""), "chkExtras")
$formDoble.Add([System.Net.Http.StringContent]::new($tokenPedido), "tokenPedido")
$formDoble.Add([System.Net.Http.StringContent]::new($csrf), "__RequestVerificationToken")
$doble = $c.PostAsync("$base/Pedido/Confirmar", $formDoble).Result
$cuerpoDoble = $doble.Content.ReadAsStringAsync().Result
"DOBLE ENVIO bloqueado: " + ($cuerpoDoble -match "ya fue procesado")

# 6. Cédula ajena (RN-038)
$p2 = GET-String "/Pedido"
$tp2 = [regex]::Match($p2.texto, 'name="tokenPedido"[^>]*value="([a-f0-9]+)"').Groups[1].Value
$csrf2 = [regex]::Match($p2.texto, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new("Juan"), "txtNombre")
$f2.Add([System.Net.Http.StringContent]::new("Calero"), "txtApellido")
$f2.Add([System.Net.Http.StringContent]::new("cliente1@heladeriamonster.com"), "txtCorreo")
$f2.Add([System.Net.Http.StringContent]::new("1712345678"), "txtCedula")
$f2.Add([System.Net.Http.StringContent]::new("2"), "cmbHelado")
$f2.Add([System.Net.Http.StringContent]::new("1"), "cmbCono")
$f2.Add([System.Net.Http.StringContent]::new(""), "chkExtras")
$f2.Add([System.Net.Http.StringContent]::new($tp2), "tokenPedido")
$f2.Add([System.Net.Http.StringContent]::new($csrf2), "__RequestVerificationToken")
$r2 = $c.PostAsync("$base/Pedido/Confirmar", $f2).Result
$c2 = $r2.Content.ReadAsStringAsync().Result
"CEDULA AJENA rechazada: " + ($c2 -match "no corresponde")

# 7. Sin helado/cono (RN-024): MSG-004/MSG-005 en servidor
$p3 = GET-String "/Pedido"
$tp3 = [regex]::Match($p3.texto, 'name="tokenPedido"[^>]*value="([a-f0-9]+)"').Groups[1].Value
$csrf3 = [regex]::Match($p3.texto, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f3 = New-Object System.Net.Http.MultipartFormDataContent
$f3.Add([System.Net.Http.StringContent]::new("Juan"), "txtNombre")
$f3.Add([System.Net.Http.StringContent]::new("Calero"), "txtApellido")
$f3.Add([System.Net.Http.StringContent]::new("cliente1@heladeriamonster.com"), "txtCorreo")
$f3.Add([System.Net.Http.StringContent]::new("0923456789"), "txtCedula")
$f3.Add([System.Net.Http.StringContent]::new(""), "cmbHelado")
$f3.Add([System.Net.Http.StringContent]::new(""), "cmbCono")
$f3.Add([System.Net.Http.StringContent]::new(""), "chkExtras")
$f3.Add([System.Net.Http.StringContent]::new($tp3), "tokenPedido")
$f3.Add([System.Net.Http.StringContent]::new($csrf3), "__RequestVerificationToken")
$r3 = $c.PostAsync("$base/Pedido/Confirmar", $f3).Result
$c3 = $r3.Content.ReadAsStringAsync().Result
"SIN SELECCION rechazada: " + (($c3 -match "Seleccione un sabor de helado") -and ($c3 -match "Seleccione un sabor de cono"))

# 8. Resumen ajeno: cliente1 no puede ver el pedido del admin (codigo 2)
$ajeno = GET-String "/Pedido/Resumen?codigo=2"
"PEDIDO AJENO bloqueado: " + ($ajeno.texto -match "no existe")

# 9. Logout y acceso bloqueado
[void]$c.GetAsync("$base/Account/Logout").Result
$trasLogout = GET-String "/Pedido/Resumen?codigo=2"
"TRAS LOGOUT exige autenticación: " + ($trasLogout.texto -match "Iniciar sesi")
