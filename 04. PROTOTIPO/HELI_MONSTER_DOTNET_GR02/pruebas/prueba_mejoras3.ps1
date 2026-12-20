# Prueba de los items 19-25 de Mejoras.md
$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http

$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

# login admin
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result

# ===== 19: imagen monster en resumen =====
$res = $c.GetAsync("$base/Pedido/Resumen?codigo=2").Result.Content.ReadAsStringAsync().Result
"Resumen con imagen monster: " + ($res -match 'monster_experiencia\.jpeg')

# ===== 20: factura sin firmas =====
$fact = $c.GetAsync("$base/Reporte/Factura?codigo=1").Result.Content.ReadAsStringAsync().Result
"Factura sin apartado de firmas: " + (-not ($fact -match 'rp-firmas|Firma del cliente'))

# ===== 21: subir imagen nueva en CRUD de helados =====
$hel = $c.GetAsync("$base/Helado/Nuevo").Result.Content.ReadAsStringAsync().Result
"CRUD muestra input de archivo: " + ($hel -match 'name="fotoNueva"')
# crear un PNG 1x1 valido
$pngB64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
$pngBytes = [Convert]::FromBase64String($pngB64)
$pngContent = New-Object System.Net.Http.ByteArrayContent(, $pngBytes)
$pngContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("image/png")
$t2 = [regex]::Match($hel, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new('Mora'), 'txtNombre')
$f2.Add([System.Net.Http.StringContent]::new(''), 'cmbImagen')
$f2.Add($pngContent, 'fotoNueva', 'mora.png')
$f2.Add([System.Net.Http.StringContent]::new('1'), 'chkActivo')
$f2.Add([System.Net.Http.StringContent]::new(''), 'codigoOriginal')
$f2.Add([System.Net.Http.StringContent]::new($t2), '__RequestVerificationToken')
$post2 = $c.PostAsync("$base/Helado/Guardar", $f2).Result
$rp2 = $post2.Content.ReadAsStringAsync().Result
"Crear helado con imagen subida: " + ($rp2 -match 'creado correctamente')
$mArchivo = [regex]::Match($rp2, 'helado_[a-z_]*nueva\d*\.png')
"Archivo generado: $($mArchivo.Value)"
$existe = Test-Path "04. PROTOTIPO\HELI_MONSTER_DOTNET_GR02\WebMonster\resources\catalogo\$($mArchivo.Value)"
"Archivo existe en catalogo: $existe"
$rImg = $c.GetAsync("$base/resources/$($mArchivo.Value)").Result
"Imagen servida: $([int]$rImg.StatusCode) $($rImg.Content.Headers.ContentType)"

# ===== 22: sin texto tecnico en el CRUD =====
"CRUD sin texto tecnico RF-HEL: " + (-not ($rp2 -match 'RF-HEL|nunca se digita'))

# ===== 23: asignacion de perfiles sin error de compilacion =====
$rAp = $c.GetAsync("$base/AsignarPerfil").Result
"GET /AsignarPerfil: $([int]$rAp.StatusCode)"

# ===== 24: factura sin codigo redirige al portal =====
$rSin = $c.GetAsync("$base/Reporte/Factura").Result
"Factura sin codigo: $([int]$rSin.StatusCode) - redirige al portal: " + ($rSin.Content.ReadAsStringAsync().Result -match 'Facturaci')

# ===== 25: portal sin el texto de instrucciones =====
$portal = $c.GetAsync("$base/Reporte").Result.Content.ReadAsStringAsync().Result
"Portal sin texto de Ctrl+P: " + (-not ($portal -match 'Seleccione un pedido para ver su factura'))
