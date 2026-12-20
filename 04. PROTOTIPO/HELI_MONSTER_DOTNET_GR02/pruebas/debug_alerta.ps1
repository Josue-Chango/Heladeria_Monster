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
$p = $c.GetAsync("$base/Pedido").Result.Content.ReadAsStringAsync().Result
[IO.File]::WriteAllText("C:\Users\josue\AppData\Local\Temp\opencode\pedido.html", $p, [Text.Encoding]::UTF8)
$m = [regex]::Match($p, 'alerta-error"[^>]*>([^<]+)')
if ($m.Success) { "ALERTA: " + $m.Groups[1].Value.Trim() } else { "sin alerta-error" }
