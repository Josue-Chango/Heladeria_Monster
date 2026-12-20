$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http
$h = New-Object System.Net.Http.HttpClientHandler
$h.UseCookies = $true
$h.CookieContainer = New-Object System.Net.CookieContainer
$c = New-Object System.Net.Http.HttpClient($h)
$c.Timeout = [TimeSpan]::FromSeconds(40)

# login
$l = $c.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$t = [regex]::Match($l, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$f.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
[void]$c.PostAsync("$base/Account/Index", $f).Result

# 1. Imágenes estáticas servidas
foreach ($img in @('catalogo/helado_chicle.jpg','catalogo/cono_mixto.jpg','catalogo/extra_galletas.jpg')) {
    $r = $c.GetAsync("$base/resources/$img").Result
    "GET /resources/$img -> $([int]$r.StatusCode), $($r.Content.Headers.ContentType)"
}

# 2. La página del pedido referencia los JPG
$p = $c.GetAsync("$base/Pedido").Result.Content.ReadAsStringAsync().Result
"Pedido usa helado_chicle.jpg: " + ($p -match 'helado_chicle\.jpg')
"Pedido usa cono_chocolate.jpg: " + ($p -match 'cono_chocolate\.jpg')
"Pedido usa extra_grageas.jpg: " + ($p -match 'extra_grageas\.jpg')

# 3. CRUD de helados lista las imágenes en el combobox
$cr = $c.GetAsync("$base/Helado/Nuevo").Result.Content.ReadAsStringAsync().Result
"CRUD combobox con JPG: " + ($cr -match 'option value="helado_chicle\.jpg"')

# 4. Factura del pedido con imágenes
$fa = $c.GetAsync("$base/Reporte/Factura?codigo=1").Result.Content.ReadAsStringAsync().Result
"Factura usa helado_menta.jpg: " + ($fa -match 'helado_menta\.jpg')
"Factura usa cono_chocolate.jpg: " + ($fa -match 'cono_chocolate\.jpg')
"Factura usa extra_pasas.jpg: " + ($fa -match 'extra_pasas\.jpg')
