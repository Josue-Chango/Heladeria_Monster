$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http
$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

# 1. Login limpio (sin hint tecnico ni "Tabla Cuenta")
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
"Login sin 'Tabla Cuenta': " + (-not ($l -match 'Tabla'))
"Login sin hint tecnico: " + (-not ($l -match 'PBKDF2|HECUE_USUARI'))

# 2. Login admin
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result

# 3. Bienvenida sin numeracion de opciones
$b = $c.GetAsync("$base/Bienvenida").Result.Content.ReadAsStringAsync().Result
"Bienvenida sin 'Opción 0': " + (-not ($b -match 'Opci[o&oacute;&]*n \d'))
"Bienvenida muestra pestaña 'Seguridad': " + ($b -match 'Seguridad')
"Bienvenida muestra 'Mantenimiento de perfiles': " + ($b -match 'Mantenimiento de perfiles')

# 4. CRUD de perfiles: listar, crear, editar, eliminar
$r0 = $c.GetAsync("$base/Perfil").Result
$p0 = $r0.Content.ReadAsStringAsync().Result
"GET /Perfil: $([int]$r0.StatusCode) - contiene ADMIN: " + ($p0 -match 'ADMIN')

# crear (obtener token)
$t2 = [regex]::Match($p0, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new(''), 'txtCodigo')
$f2.Add([System.Net.Http.StringContent]::new('Repartidor'), 'txtDescripcion')
$f2.Add([System.Net.Http.StringContent]::new('Prueba de crud de perfiles'), 'txtObservaciones')
$f2.Add([System.Net.Http.StringContent]::new(''), 'codigoOriginal')
$f2.Add([System.Net.Http.StringContent]::new($t2), '__RequestVerificationToken')
$p1 = $c.PostAsync("$base/Perfil/Guardar", $f2).Result.Content.ReadAsStringAsync().Result
"Crear perfil Repartidor: " + ($p1 -match 'REPARTID|creado correctamente')

# editar
$t3 = [regex]::Match($p1, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f3 = New-Object System.Net.Http.MultipartFormDataContent
$f3.Add([System.Net.Http.StringContent]::new(''), 'txtCodigo')
$f3.Add([System.Net.Http.StringContent]::new('Repartidor de pedidos'), 'txtDescripcion')
$f3.Add([System.Net.Http.StringContent]::new('Actualizado'), 'txtObservaciones')
$f3.Add([System.Net.Http.StringContent]::new('REPARTID'), 'codigoOriginal')
$f3.Add([System.Net.Http.StringContent]::new($t3), '__RequestVerificationToken')
$p2 = $c.PostAsync("$base/Perfil/Guardar", $f3).Result.Content.ReadAsStringAsync().Result
"Editar perfil REPARTID: " + ($p2 -match 'REPARTID actualizado correctamente')

# eliminar
$t4 = [regex]::Match($p2, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f4 = New-Object System.Net.Http.MultipartFormDataContent
$f4.Add([System.Net.Http.StringContent]::new('REPARTID'), 'codigo')
$f4.Add([System.Net.Http.StringContent]::new($t4), '__RequestVerificationToken')
$p3 = $c.PostAsync("$base/Perfil/Eliminar", $f4).Result.Content.ReadAsStringAsync().Result
"Eliminar perfil REPARTID: " + ($p3 -match 'REPARTID eliminado correctamente')

# 5. Eliminar perfil con asignaciones debe rechazarse
$t5 = [regex]::Match($p3, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f5 = New-Object System.Net.Http.MultipartFormDataContent
$f5.Add([System.Net.Http.StringContent]::new('ADMIN'), 'codigo')
$f5.Add([System.Net.Http.StringContent]::new($t5), '__RequestVerificationToken')
$p4 = $c.PostAsync("$base/Perfil/Eliminar", $f5).Result.Content.ReadAsStringAsync().Result
"Eliminar ADMIN con asignaciones rechazado: " + ($p4 -match 'tiene opciones o cuentas')
