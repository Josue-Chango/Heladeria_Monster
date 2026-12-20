# Prueba: asignación en tiempo real (cada movimiento se guarda al instante)
$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"

function EstadoPerfil($perfil) {
    $r = & $sqlcmd -S localhost -E -d sihm_gr02 -f 65001 -C -Q "SET NOCOUNT ON; SELECT u.HECUE_USUARI FROM XEUXP_USUPE up INNER JOIN HECUE_CUENTA u ON u.HECUE_USUARI = up.HECUE_USUARI WHERE up.XEPER_CODIGO = '$perfil' AND up.XEUXP_FECRET IS NULL ORDER BY u.HECUE_USUARI" -h -1 2>$null
    ($r | Where-Object { $_.Trim() -ne '' }) -join ','
}

$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result

"Estado inicial de VENDE: $(EstadoPerfil 'VENDE')"

# 1. ObtenerListas (como la vista) y Asignar una cuenta individual
$ap = $c.GetAsync("$base/AsignarPerfil").Result.Content.ReadAsStringAsync().Result
$tk = [regex]::Match($ap, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$listas = $c.GetAsync("$base/AsignarPerfil/ObtenerListas?idPerfil=VENDE").Result.Content.ReadAsStringAsync().Result
"EN VENDE antes - cliente1 en asignados: " + ($listas -match '"claveUsuario":"cliente1"[^{]*?asignados') -join ''
# asignar cliente1 a VENDE (como hace la vista)
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new('VENDE'), 'idPerfil')
$f2.Add([System.Net.Http.StringContent]::new('cliente1'), 'add')
$f2.Add([System.Net.Http.StringContent]::new(''), 'remove')
$f2.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
$r2 = $c.PostAsync("$base/AsignarPerfil/Guardar", $f2).Result
"Asignar cliente1 -> VENDE: " + ($r2.Content.ReadAsStringAsync().Result -match 'success')
$despues = $c.GetAsync("$base/AsignarPerfil/ObtenerListas?idPerfil=VENDE").Result.Content.ReadAsStringAsync().Result
"EN VENDE despues - cliente1 asignado: " + ($despues -match '"claveUsuario":"cliente1"')
"BD: $(EstadoPerfil 'VENDE')"

# 2. Retirar de nuevo (tiempo real)
$f3 = New-Object System.Net.Http.MultipartFormDataContent
$f3.Add([System.Net.Http.StringContent]::new('VENDE'), 'idPerfil')
$f3.Add([System.Net.Http.StringContent]::new(''), 'add')
$f3.Add([System.Net.Http.StringContent]::new('cliente1'), 'remove')
$f3.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
[void]$c.PostAsync("$base/AsignarPerfil/Guardar", $f3).Result
$despues2 = $c.GetAsync("$base/AsignarPerfil/ObtenerListas?idPerfil=VENDE").Result.Content.ReadAsStringAsync().Result
"Retirar cliente1 -> aparece en no asignados: " + ($despues2 -match '"claveUsuario":"cliente1"')
"BD final: $(EstadoPerfil 'VENDE')"

# 3. 'Asignar todas' de CLIENTE (debe mover todas menos la propia si fuera el caso)
$listasC = $c.GetAsync("$base/AsignarPerfil/ObtenerListas?idPerfil=CLIENTE").Result.Content.ReadAsStringAsync().Result
$claves = ([regex]::Matches($listasC, '"claveUsuario":"([^"]+)"[^}]*?asignados') | ForEach-Object { $_.Groups[1].Value })
# tomar solo las no asignadas del perfil CLIENTE (deben estar todas menos cliente1/juperez? segun seed)
$f4 = New-Object System.Net.Http.MultipartFormDataContent
$f4.Add([System.Net.Http.StringContent]::new('CLIENTE'), 'idPerfil')
$f4.Add([System.Net.Http.StringContent]::new(($claves -join ',')), 'add')
$f4.Add([System.Net.Http.StringContent]::new(''), 'remove')
$f4.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
[void]$c.PostAsync("$base/AsignarPerfil/Guardar", $f4).Result
"Asignar todas (CLIENTE) -> todas las cuentas quedan en CLIENTE: $(EstadoPerfil 'CLIENTE')"
