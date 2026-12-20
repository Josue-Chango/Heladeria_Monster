$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http
$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.AllowAutoRedirect = $false
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('lufernandez3'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
$p1 = $c.PostAsync("$base/Account/Index", $f).Result
"login: $([int]$p1.StatusCode) -> $($p1.Headers.Location)"

$mc = $c.GetAsync("$base/Account/MiCuenta").Result.Content.ReadAsStringAsync().Result
$t5 = [regex]::Match($mc, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
"token MiCuenta: " + $(if ($t5) { "ok" } else { "NO" })
$f5 = New-Object System.Net.Http.MultipartFormDataContent
$f5.Add([System.Net.Http.StringContent]::new('Lucia'), 'txtNombre')
$f5.Add([System.Net.Http.StringContent]::new('Fernandez'), 'txtApellido')
$f5.Add([System.Net.Http.StringContent]::new('lucia.nueva@correo.com'), 'txtCorreo')
$f5.Add([System.Net.Http.StringContent]::new(''), 'txtDocumento')
$f5.Add([System.Net.Http.StringContent]::new(''), 'txtPasswordNueva')
$f5.Add([System.Net.Http.StringContent]::new(''), 'txtPasswordConfirmar')
$f5.Add([System.Net.Http.StringContent]::new($t5), '__RequestVerificationToken')
$r5 = $c.PostAsync("$base/Account/ActualizarMiCuenta", $f5).Result
"POST: $([int]$r5.StatusCode) -> $($r5.Headers.Location)"
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"
& $sqlcmd -S localhost -E -d sihm_gr02 -f 65001 -C -Q "SET NOCOUNT ON; SELECT HECLI_CODIGO, HECLI_CORREO FROM HECLI_CLIENTE WHERE HECLI_CODIGO = 7;" -h -1 2>$null
