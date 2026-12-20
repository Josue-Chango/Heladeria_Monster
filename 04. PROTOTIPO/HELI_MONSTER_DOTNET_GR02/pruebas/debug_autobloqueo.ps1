$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http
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
$ap = $c.GetAsync("$base/AsignarPerfil").Result.Content.ReadAsStringAsync().Result
$tk = [regex]::Match($ap, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
# admin intenta quitarse su perfil ACTIVO (ADMIN)
$f4 = New-Object System.Net.Http.MultipartFormDataContent
$f4.Add([System.Net.Http.StringContent]::new('ADMIN'), 'idPerfil')
$f4.Add([System.Net.Http.StringContent]::new(''), 'add')
$f4.Add([System.Net.Http.StringContent]::new('admin'), 'remove')
$f4.Add([System.Net.Http.StringContent]::new($tk), '__RequestVerificationToken')
$r4 = $c.PostAsync("$base/AsignarPerfil/Guardar", $f4).Result
"Quitar el perfil activo propio -> rechazado: " + ($r4.Content.ReadAsStringAsync().Result -match 'auto-bloqueo')
