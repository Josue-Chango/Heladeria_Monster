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
$r = $c.GetAsync("$base/Reporte/Pedidos?helado=2").Result
$rp = $r.Content.ReadAsStringAsync().Result
$m = [regex]::Match($rp, '(?s)<h2>.*?</h2>\s*<p>.*?</p>')
if ($m.Success) { $m.Value }
$m2 = [regex]::Match($rp, '(?s)CS\d+[^\r\n]*')
if ($m2.Success) { $m2.Value }
$m3 = [regex]::Match($rp, '(?s)Showing a modal dialog box[^\r\n]*')
if ($m3.Success) { $m3.Value }
$m4 = [regex]::Match($rp, '(?s)The type or namespace[^\r\n]*|does not exist in the namespace[^\r\n]*|CS\d+: ([^\r\n]+)')
if ($m4.Success) { $m4.Value }
[IO.File]::WriteAllText("C:\Users\josue\AppData\Local\Temp\opencode\error_compilacion.html", $rp, [Text.Encoding]::UTF8)
"guardado"
