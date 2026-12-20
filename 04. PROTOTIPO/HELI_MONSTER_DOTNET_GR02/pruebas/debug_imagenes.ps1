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
$cr = $c.GetAsync("$base/Helado/Nuevo").Result.Content.ReadAsStringAsync().Result
$m = [regex]::Match($cr, 'id="cmbImagen"')
if ($m.Success) { $cr.Substring($m.Index - 20, 700) }
# listado de opciones del catálogo en la tabla
$m2 = [regex]::Match($cr, 'HEL-CHI')
"Tabla contiene HEL-CHI: " + $m2.Success
