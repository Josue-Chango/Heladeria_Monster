$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http
$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

# login como el cliente registrado
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('pezambrano'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result

$p = $c.GetAsync("$base/Pedido").Result.Content.ReadAsStringAsync().Result
$tp = [regex]::Match($p, 'name="tokenPedido"[^>]*value="([a-f0-9]+)"').Groups[1].Value
$cs = [regex]::Match($p, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
"token: $tp"
$fp = New-Object System.Net.Http.MultipartFormDataContent
$fp.Add([System.Net.Http.StringContent]::new('Pedro'), 'txtNombre')
$fp.Add([System.Net.Http.StringContent]::new('Zambrano'), 'txtApellido')
$fp.Add([System.Net.Http.StringContent]::new('pedro@correo.com'), 'txtCorreo')
$fp.Add([System.Net.Http.StringContent]::new(''), 'txtCedula')
$fp.Add([System.Net.Http.StringContent]::new('1'), 'cmbHelado')
$fp.Add([System.Net.Http.StringContent]::new('1'), 'cmbCono')
$fp.Add([System.Net.Http.StringContent]::new(''), 'chkExtras')
$fp.Add([System.Net.Http.StringContent]::new(''), 'txtObservaciones')
$fp.Add([System.Net.Http.StringContent]::new($tp), 'tokenPedido')
$fp.Add([System.Net.Http.StringContent]::new($cs), '__RequestVerificationToken')
$post = $c.PostAsync("$base/Pedido/Confirmar", $fp).Result
"status: $([int]$post.StatusCode)"
$rp = $post.Content.ReadAsStringAsync().Result
$m = [regex]::Match($rp, 'alerta-error"[^>]*>([^<]+)')
if ($m.Success) { "ERROR: " + $m.Groups[1].Value } else { "sin alerta-error" }
"resumen: " + ($rp -match 'Resumen del pedido')
$m2 = [regex]::Match($rp, 'resumen-codigo')
if ($m2.Success) { $rp.Substring($m2.Index, 400) }
