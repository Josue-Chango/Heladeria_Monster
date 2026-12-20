$login = Invoke-WebRequest -Uri 'http://localhost:8090/Account/Index' -UseBasicParsing -SessionVariable ses
$m = [regex]::Match($login.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
$post = Invoke-WebRequest -Uri 'http://localhost:8090/Account/Index' -Method Post -Body @{
    txtUsuario = 'admin'; txtPassword = 'Admin123'; __RequestVerificationToken = $m.Groups[1].Value
} -WebSession $ses -UseBasicParsing -MaximumRedirection 5
"POST final URL: $($post.BaseResponse.ResponseUri)"
"POST contiene 'Iniciar sesión': " + ($post.Content -match 'Iniciar sesi')
"POST contiene 'No fue posible': " + ($post.Content -match 'No fue posible')
$b = Invoke-WebRequest -Uri 'http://localhost:8090/Bienvenida' -WebSession $ses -UseBasicParsing
"GET Bienvenida final URL: $($b.BaseResponse.ResponseUri)"
"Bienvenida contiene Hola: " + ($b.Content -match 'Hola')
"Bienvenida contiene login: " + ($b.Content -match 'Iniciar sesi')
"Bienvenida contiene barra menu: " + ($b.Content -match 'menu-dinamico')
"Bienvenida contiene accesos: " + ($b.Content -match 'class="acceso"')
$ini = $b.Content.IndexOf('<body')
$b.Content.Substring($ini, [Math]::Min(1200, $b.Content.Length - $ini))
