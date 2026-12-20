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
$f.Add([System.Net.Http.StringContent]::new('pezambrano'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result
$r = $c.GetAsync("$base/Reporte/Factura?codigo=1").Result
"status: $([int]$r.StatusCode)"
$rp = $r.Content.ReadAsStringAsync().Result
"es la pagina de factura: " + ($rp -match 'rp-pagina')
"contiene el pedido 1: " + ($rp -match 'HEP-00000001')
"contiene CLIENTE: " + ($rp -match 'Juan Calero')
"contiene helado Menta: " + ($rp -match 'Menta')
"contiene Consumidor Final si no hay doc: " + ($rp -match 'Consumidor Final|1712345678')
