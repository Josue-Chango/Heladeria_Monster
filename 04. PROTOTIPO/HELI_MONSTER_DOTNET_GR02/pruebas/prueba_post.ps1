Add-Type -AssemblyName System.Net.Http
$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

$l = $c.GetAsync('http://localhost:8090/Account/Index').Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('cliente1'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Cliente123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync('http://localhost:8090/Account/Index', $f).Result

$p = $c.GetAsync('http://localhost:8090/Pedido').Result.Content.ReadAsStringAsync().Result
$tp = [regex]::Match($p, 'name="tokenPedido"[^>]*value="([a-f0-9]+)"').Groups[1].Value
$cs = [regex]::Match($p, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value

$g = New-Object System.Net.Http.MultipartFormDataContent
$g.Add([System.Net.Http.StringContent]::new('Juan'), 'txtNombre')
$g.Add([System.Net.Http.StringContent]::new('Calero'), 'txtApellido')
$g.Add([System.Net.Http.StringContent]::new('cliente1@heladeriamonster.com'), 'txtCorreo')
$g.Add([System.Net.Http.StringContent]::new('0923456789'), 'txtCedula')
$g.Add([System.Net.Http.StringContent]::new('2'), 'cmbHelado')
$g.Add([System.Net.Http.StringContent]::new('1'), 'cmbCono')
$g.Add([System.Net.Http.StringContent]::new('2,3'), 'chkExtras')
$g.Add([System.Net.Http.StringContent]::new('Prueba'), 'txtObservaciones')
$g.Add([System.Net.Http.StringContent]::new($tp), 'tokenPedido')
$g.Add([System.Net.Http.StringContent]::new($cs), '__RequestVerificationToken')
$r = $c.PostAsync('http://localhost:8090/Pedido/Confirmar', $g).Result
$b = $r.Content.ReadAsStringAsync().Result
[IO.File]::WriteAllText('C:\Users\josue\AppData\Local\Temp\opencode\post_respuesta.html', $b, [Text.Encoding]::UTF8)
'status: ' + [int]$r.StatusCode
