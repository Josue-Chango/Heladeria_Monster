Add-Type -AssemblyName System.Net.Http
$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

# login admin
$l = $c.GetAsync('http://localhost:8090/Account/Index').Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync('http://localhost:8090/Account/Index', $f).Result

# 1. ObtenerArbol del menú dinámico (JSON)
$arbol = $c.GetAsync('http://localhost:8090/MenuDinamico/ObtenerArbol?idPerfil=CLIENTE').Result
$json = $arbol.Content.ReadAsStringAsync().Result
"ARBOL: $([int]$arbol.StatusCode) - contiene Registrar pedido asignado=true: " + ($json -match '"nombre":"Registrar pedido"[^}]*"asignado":true')
"ARBOL - Mantenimiento de helados asignado=false: " + ($json -match '"nombre":"Mantenimiento de helados"[^}]*"asignado":false')

# 2. ObtenerListas de AsignarPerfil (JSON)
$listas = $c.GetAsync('http://localhost:8090/AsignarPerfil/ObtenerListas?idPerfil=CLIENTE').Result
$jsonListas = $listas.Content.ReadAsStringAsync().Result
"LISTAS: $([int]$listas.StatusCode) - cliente1 asignado: " + ($jsonListas -match '"claveUsuario":"cliente1"')

# 3. GuardarPermisos: asignar y retirar una opción (retiro lógico)
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new('CLIENTE'), 'idPerfil')
$f2.Add([System.Net.Http.StringContent]::new('001,002,003,013,004'), 'codigos')
$cs = $c.GetAsync('http://localhost:8090/MenuDinamico').Result.Content.ReadAsStringAsync().Result
$tk = [regex]::Match($cs, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
$guardar = $c.PostAsync('http://localhost:8090/MenuDinamico/GuardarPermisos', $f2).Result
$rGuardar = $guardar.Content.ReadAsStringAsync().Result
"GUARDAR PERMISOS: $([int]$guardar.StatusCode) - exito: " + ($rGuardar -match '"success":true')

# 4. Guardar cambios en AsignarPerfil: quitar cliente1 del perfil CLIENTE y volver
$f3 = New-Object System.Net.Http.MultipartFormDataContent
$f3.Add([System.Net.Http.StringContent]::new('CLIENTE'), 'idPerfil')
$f3.Add([System.Net.Http.StringContent]::new(''), 'add')
$f3.Add([System.Net.Http.StringContent]::new('cliente1'), 'remove')
$cs3 = $c.GetAsync('http://localhost:8090/AsignarPerfil').Result.Content.ReadAsStringAsync().Result
$tk3 = [regex]::Match($cs3, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f3.Add([System.Net.Http.StringContent]::new($tk3), '__RequestVerificationToken')
$g3 = $c.PostAsync('http://localhost:8090/AsignarPerfil/Guardar', $f3).Result
"ASIGNAR PERFIL (retirar): $([int]$g3.StatusCode) - " + $g3.Content.ReadAsStringAsync().Result

# devolverlo
$f4 = New-Object System.Net.Http.MultipartFormDataContent
$f4.Add([System.Net.Http.StringContent]::new('CLIENTE'), 'idPerfil')
$f4.Add([System.Net.Http.StringContent]::new('cliente1'), 'add')
$f4.Add([System.Net.Http.StringContent]::new(''), 'remove')
$f4.Add([System.Net.Http.StringContent]::new($tk3), '__RequestVerificationToken')
$g4 = $c.PostAsync('http://localhost:8090/AsignarPerfil/Guardar', $f4).Result
"ASIGNAR PERFIL (devolver): $([int]$g4.StatusCode) - " + $g4.Content.ReadAsStringAsync().Result

# 5. Acceso denegado sin permiso: restaurar permisos de CLIENTE y re-loguear
$f6 = New-Object System.Net.Http.MultipartFormDataContent
$f6.Add([System.Net.Http.StringContent]::new('CLIENTE'), 'idPerfil')
$f6.Add([System.Net.Http.StringContent]::new('001,002,003,013'), 'codigos')
$f6.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
[void]$c.PostAsync('http://localhost:8090/MenuDinamico/GuardarPermisos', $f6).Result

[void]$c.GetAsync('http://localhost:8090/Account/Logout').Result
$l2 = $c.GetAsync('http://localhost:8090/Account/Index').Result.Content.ReadAsStringAsync().Result
$t2 = [regex]::Match($l2, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f5 = New-Object System.Net.Http.MultipartFormDataContent
$f5.Add([System.Net.Http.StringContent]::new('cliente1'), 'txtUsuario')
$f5.Add([System.Net.Http.StringContent]::new('Cliente123'), 'txtPassword')
$f5.Add([System.Net.Http.StringContent]::new($t2), '__RequestVerificationToken')
[void]$c.PostAsync('http://localhost:8090/Account/Index', $f5).Result
$rHelado = $c.GetAsync('http://localhost:8090/Helado').Result
$contenido = $rHelado.Content.ReadAsStringAsync().Result
"CLIENTE accede a /Helado -> redirige a Menu con sinPermiso: " + ($contenido -match 'sinPermiso|No tiene permiso')
