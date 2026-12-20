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

# 1. resumen (pedido 2 pertenece al admin)
$res = $c.GetAsync("$base/Pedido/Resumen?codigo=2").Result
"resumen status: $([int]$res.StatusCode)"
$rc = $res.Content.ReadAsStringAsync().Result
"Resumen con imagen monster: " + ($rc -match 'monster_experiencia\.jpeg')

# 2. crear helado con imagen
$hel = $c.GetAsync("$base/Helado/Nuevo").Result.Content.ReadAsStringAsync().Result
$pngB64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
$pngBytes = [Convert]::FromBase64String($pngB64)
$pngContent = New-Object System.Net.Http.ByteArrayContent(, $pngBytes)
$pngContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("image/png")
$t2 = [regex]::Match($hel, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new('Mora'), 'txtNombre')
$f2.Add([System.Net.Http.StringContent]::new(''), 'cmbImagen')
$f2.Add($pngContent, 'fotoNueva', 'mora.png')
$f2.Add([System.Net.Http.StringContent]::new('1'), 'chkActivo')
$f2.Add([System.Net.Http.StringContent]::new(''), 'codigoOriginal')
$f2.Add([System.Net.Http.StringContent]::new($t2), '__RequestVerificationToken')
$rp2 = $c.PostAsync("$base/Helado/Guardar", $f2).Result.Content.ReadAsStringAsync().Result
$m2 = [regex]::Match($rp2, 'alerta-error"[^>]*>([^<]+)')
if ($m2.Success) { "ERROR: " + $m2.Groups[1].Value } else { "creado: " + ($rp2 -match 'creado correctamente') }
$m3 = [regex]::Match($rp2, 'helado_[a-z_]*nueva\d*\.png')
"archivo subido: $($m3.Value)"
if ($m3.Success) {
    $rImg = $c.GetAsync("$base/resources/$($m3.Value)").Result
    "imagen servida: $([int]$rImg.StatusCode) $($rImg.Content.Headers.ContentType)"
}
