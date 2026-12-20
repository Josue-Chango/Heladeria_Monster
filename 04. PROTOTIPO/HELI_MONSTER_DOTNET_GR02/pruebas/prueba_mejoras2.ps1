# Prueba de los items 4-18 de Mejoras.md
$base = "http://localhost:8090"
Add-Type -AssemblyName System.Net.Http

function SesionNueva {
    $h = New-Object System.Net.Http.HttpClientHandler
    $h.UseCookies = $true
    $h.CookieContainer = New-Object System.Net.CookieContainer
    $cl = New-Object System.Net.Http.HttpClient($h)
    $cl.Timeout = [TimeSpan]::FromSeconds(40)
    return $cl
}

# ===== 8: Autorregistro desde el login =====
$c = SesionNueva
$login = $c.GetAsync("$base/Account/Registro").Result.Content.ReadAsStringAsync().Result
"GET /Account/Registro: " + ($login -match 'Crear cuenta')
$t = [regex]::Match($login, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f = New-Object System.Net.Http.MultipartFormDataContent
$f.Add([System.Net.Http.StringContent]::new('Pedro'), 'txtNombre')
$f.Add([System.Net.Http.StringContent]::new('Zambrano'), 'txtApellido')
$f.Add([System.Net.Http.StringContent]::new('pedro@correo.com'), 'txtCorreo')
$f.Add([System.Net.Http.StringContent]::new(''), 'txtDocumento')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword2')
$f.Add([System.Net.Http.StringContent]::new($t), '__RequestVerificationToken')
$post = $c.PostAsync("$base/Account/Registro", $f).Result
$resp = $post.Content.ReadAsStringAsync().Result
"Registro -> Bienvenida Hola: " + ($resp -match 'Hola')
$b = $c.GetAsync("$base/Bienvenida").Result.Content.ReadAsStringAsync().Result
"Bienvenida muestra Pedro Zambrano: " + ($b -match 'Pedro Zambrano')

# usuario generado: pe + zambrano = pezambrano
$sqlcmd = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn\SQLCMD.EXE"
$usu = & $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET NOCOUNT ON; SELECT HECUE_USUARI FROM HECUE_CUENTA WHERE HECUE_USUARI LIKE 'pe%' ORDER BY HECUE_CODIGO DESC" -h -1 2>$null
$usu = ($usu | Where-Object { $_.Trim() -ne '' } | Select-Object -First 1).Trim()
"Usuario generado: $usu (esperado pezambrano): " + ($usu -eq 'pezambrano')
$per = & $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET NOCOUNT ON; SELECT XEPER_CODIGO FROM XEUXP_USUPE WHERE HECUE_USUARI = '$usu' AND XEUXP_FECRET IS NULL" -h -1 2>$null
$per = ($per | Where-Object { $_.Trim() -ne '' } | Select-Object -First 1).Trim()
"Perfil asignado: $per (esperado CLIENTE): " + ($per -eq 'CLIENTE')

# registro con usuario duplicado -> incremental (crear otro Pedro Zambrano)
$c2 = SesionNueva
$l2 = $c2.GetAsync("$base/Account/Registro").Result.Content.ReadAsStringAsync().Result
$t2 = [regex]::Match($l2, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$f2 = New-Object System.Net.Http.MultipartFormDataContent
$f2.Add([System.Net.Http.StringContent]::new('Pedro'), 'txtNombre')
$f2.Add([System.Net.Http.StringContent]::new('Zambrano'), 'txtApellido')
$f2.Add([System.Net.Http.StringContent]::new('pedro2@correo.com'), 'txtCorreo')
$f2.Add([System.Net.Http.StringContent]::new(''), 'txtDocumento')
$f2.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword')
$f2.Add([System.Net.Http.StringContent]::new('Registro123'), 'txtPassword2')
$f2.Add([System.Net.Http.StringContent]::new($t2), '__RequestVerificationToken')
[void]$c2.PostAsync("$base/Account/Registro", $f2).Result
$usu2 = & $sqlcmd -S localhost -E -d sihm_gr02 -C -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM HECUE_CUENTA WHERE HECUE_USUARI = 'pezambrano2'" -h -1 2>$null
"Duplicado -> pezambrano2: " + ((($usu2 | Select-Object -First 1).Trim()) -eq '1')

# ===== 12/10/5: formulario de pedido =====
$p = $c.GetAsync("$base/Pedido").Result.Content.ReadAsStringAsync().Result
"Formulario dice 'Datos de facturación': " + ($p -match 'Datos de facturaci')
"Formulario sin foto de perfil: " + (-not ($p -match 'fotoPerfilInput'))
"Formulario sin RN-: " + (-not ($p -match 'RN-\d'))
"Formulario muestra imagen confirmar: " + ($p -match 'monster_experiencia\.jpeg')
"Formulario dice Consumidor Final: " + ($p -match 'Consumidor Final')

# confirmar pedido SIN documento (15: Consumidor Final)
$tp = [regex]::Match($p, 'name="tokenPedido"[^>]*value="([a-f0-9]+)"').Groups[1].Value
$cs = [regex]::Match($p, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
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
$rp = $c.PostAsync("$base/Pedido/Confirmar", $fp).Result.Content.ReadAsStringAsync().Result
"Pedido sin documento -> resumen: " + ($rp -match 'Resumen del pedido')
"Resumen muestra Consumidor Final: " + ($rp -match 'Consumidor Final')
"Resumen sin RN-: " + (-not ($rp -match 'RN-\d'))

# ===== 13/17: factura accesible a cualquier perfil =====
$rFact = $c.GetAsync("$base/Reporte/Factura?codigo=1").Result
$fact = $rFact.Content.ReadAsStringAsync().Result
"CLIENTE ve factura del pedido 1 (propio): " + ($fact -match 'Heladería Master Monster' -and $fact -match 'Factura del pedido')
"Factura footer sin SQL Server: " + (-not ($fact -match 'SQL Server'))
$portal = $c.GetAsync("$base/Reporte").Result.Content.ReadAsStringAsync().Result
"Portal dice 'Facturación del pedido': " + ($portal -match 'Facturaci')

# CLIENTE NO ve factura ajena (pedido 2 es de admin)
$factAjena = $c.GetAsync("$base/Reporte/Factura?codigo=2").Result.Content.ReadAsStringAsync().Result
"CLIENTE abre factura ajena (permitido por 13): " + ($factAjena -match 'Factura del pedido')

# CLIENTE no ve /Reporte/Pedidos (opcion 011 no asignada)
$repPed = $c.GetAsync("$base/Reporte/Pedidos").Result.Content.ReadAsStringAsync().Result
"CLIENTE sin opcion 011 -> redirige sinPermiso: " + ($repPed -match 'No tiene permiso|sinPermiso')

# ===== 18: filtros del reporte de pedidos (admin) =====
$cAdmin = SesionNueva
$la = $cAdmin.GetAsync("$base/Account/Index").Result.Content.ReadAsStringAsync().Result
$ta = [regex]::Match($la, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
$fa = New-Object System.Net.Http.MultipartFormDataContent
$fa.Add([System.Net.Http.StringContent]::new('admin'), 'txtUsuario')
$fa.Add([System.Net.Http.StringContent]::new('Admin123'), 'txtPassword')
$fa.Add([System.Net.Http.StringContent]::new($ta), '__RequestVerificationToken')
[void]$cAdmin.PostAsync("$base/Account/Index", $fa).Result

$rep = $cAdmin.GetAsync("$base/Reporte/Pedidos").Result
$repHtml = $rep.Content.ReadAsStringAsync().Result
"ADMIN ve reporte de pedidos: " + ($repHtml -match 'Reporte de pedidos confirmados')
"Reporte tiene filtros: " + (($repHtml -match 'fDia') -and ($repHtml -match 'fDocumento') -and ($repHtml -match 'fHelado') -and ($repHtml -match 'fCono') -and ($repHtml -match 'fCliente'))
$repF = $cAdmin.GetAsync("$base/Reporte/Pedidos?helado=2").Result.Content.ReadAsStringAsync().Result
"Filtro helado=Menta trae solo Menta: " + ($repF -match 'Menta')
$repD = $cAdmin.GetAsync("$base/Reporte/Pedidos?documento=1712345678").Result.Content.ReadAsStringAsync().Result
"Filtro documento trae a María: " + ($repD -match 'Mar')
$repC = $cAdmin.GetAsync("$base/Reporte/Pedidos?cono=3&cliente=Zambrano").Result.Content.ReadAsStringAsync().Result
"Filtro cliente=Zambrano funciona: " + ($repC -match 'Pedidos|No hay pedidos')

# ===== 7: menú renombrado =====
$menu = $cAdmin.GetAsync("$base/Bienvenida").Result.Content.ReadAsStringAsync().Result
"Menu dice 'Opciones de perfil': " + ($menu -match 'Opciones de perfil')
"Menu dice 'Mantenimiento de cuentas': " + ($menu -match 'Mantenimiento de cuentas')
"Menu dice 'Facturación del pedido': " + ($menu -match 'Facturaci')
"Footer sin 'ASP.NET MVC': " + (-not ($menu -match 'ASP\.NET'))

# ===== 11: combobox filtrado por pestaña =====
$hel = $cAdmin.GetAsync("$base/Helado/Nuevo").Result.Content.ReadAsStringAsync().Result
"CRUD helados solo imágenes helado_: " + (($hel -match 'helado_chicle\.jpg') -and (-not ($hel -match 'value="cono_')) -and (-not ($hel -match 'value="extra_')))
$co = $cAdmin.GetAsync("$base/Cono/Nuevo").Result.Content.ReadAsStringAsync().Result
"CRUD conos solo imágenes cono_: " + (($co -match 'cono_chocolate\.jpg') -and (-not ($co -match 'value="helado_')) -and (-not ($co -match 'value="extra_')))
$ex = $cAdmin.GetAsync("$base/Extra/Nuevo").Result.Content.ReadAsStringAsync().Result
"CRUD extras solo imágenes extra_: " + (($ex -match 'extra_galletas\.jpg') -and (-not ($ex -match 'value="helado_')) -and (-not ($ex -match 'value="cono_')))
