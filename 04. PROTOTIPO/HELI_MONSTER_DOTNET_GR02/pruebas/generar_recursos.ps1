# Generador de SVG del catálogo de la Heladería Master Monster.
param([string]$Dest = "04. PROTOTIPO\HELI_MONSTER_DOTNET_GR02\WebMonster\resources")

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force "$Dest\catalogo" | Out-Null
New-Item -ItemType Directory -Force "$Dest\fotos_clientes" | Out-Null

function Cono([string]$nombre, [string]$colorSabor, [string]$colorBanda, [string]$etiqueta) {
@"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200">
  <defs>
    <linearGradient id="waffle" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0" stop-color="#e8b06a"/><stop offset="1" stop-color="#c98a3d"/>
    </linearGradient>
  </defs>
  <ellipse cx="100" cy="182" rx="62" ry="9" fill="#000" opacity="0.07"/>
  <path d="M62 74 L100 178 L138 74 Z" fill="url(#waffle)" stroke="#a86f2c" stroke-width="3"/>
  <path d="M62 74 L138 74" stroke="#a86f2c" stroke-width="4"/>
  <path d="M75 106 L125 106 M82 126 L118 126 M90 146 L110 146" stroke="#a86f2c" stroke-width="2.4" opacity="0.75"/>
  <path d="M62 74 C62 60 82 52 100 52 C118 52 138 60 138 74 Z" fill="$colorSabor" stroke="#00000022" stroke-width="2"/>
  <path d="M62 74 L138 74 L133 64 L67 64 Z" fill="$colorBanda" opacity="0.9"/>
  <circle cx="84" cy="56" r="4" fill="#ffffff" opacity="0.5"/>
  <circle cx="112" cy="58" r="3.4" fill="#ffffff" opacity="0.5"/>
  <text x="100" y="196" text-anchor="middle" font-family="Segoe UI, Arial" font-size="13" font-weight="600" fill="#5d4037">$etiqueta</text>
</svg>
"@ | Set-Content -Path "$Dest\catalogo\$nombre" -Encoding UTF8
}

function Helado([string]$nombre, [string]$colorSabor, [string]$etiqueta, [string]$detalle) {
@"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200">
  <defs>
    <linearGradient id="waffle" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0" stop-color="#e8b06a"/><stop offset="1" stop-color="#c98a3d"/>
    </linearGradient>
  </defs>
  <ellipse cx="100" cy="182" rx="62" ry="9" fill="#000" opacity="0.07"/>
  <path d="M62 84 L100 178 L138 84 Z" fill="url(#waffle)" stroke="#a86f2c" stroke-width="3"/>
  <path d="M62 84 L138 84" stroke="#a86f2c" stroke-width="4"/>
  <path d="M75 112 L125 112 M82 130 L118 130 M90 148 L110 148" stroke="#a86f2c" stroke-width="2.4" opacity="0.75"/>
  <circle cx="100" cy="66" r="40" fill="$colorSabor" stroke="#00000018" stroke-width="2"/>
  <path d="M64 56 C74 30 126 30 136 56 C126 66 74 66 64 56 Z" fill="$colorSabor" stroke="#00000010" stroke-width="2"/>
  $detalle
  <circle cx="84" cy="50" r="7" fill="#ffffff" opacity="0.35"/>
  <text x="100" y="196" text-anchor="middle" font-family="Segoe UI, Arial" font-size="13" font-weight="600" fill="#5d4037">$etiqueta</text>
</svg>
"@ | Set-Content -Path "$Dest\catalogo\$nombre" -Encoding UTF8
}

function Extra([string]$nombre, [string]$cuerpo, [string]$etiqueta) {
@"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 200 200" width="200" height="200">
  <ellipse cx="100" cy="182" rx="62" ry="9" fill="#000" opacity="0.07"/>
  $cuerpo
  <text x="100" y="196" text-anchor="middle" font-family="Segoe UI, Arial" font-size="13" font-weight="600" fill="#5d4037">$etiqueta</text>
</svg>
"@ | Set-Content -Path "$Dest\catalogo\$nombre" -Encoding UTF8
}

# ---- Helados ----
Helado "helado_chicle.svg" "#f48fb1" "Chicle" (
    [string]::Join("", @('<circle cx="92" cy="70" r="4" fill="#5c6bc0"/><circle cx="108" cy="62" r="4" fill="#66bb6a"/><circle cx="120" cy="74" r="4" fill="#ffca28"/><circle cx="80" cy="58" r="4" fill="#ef5350"/><circle cx="100" cy="78" r="4" fill="#26c6da"/>'))
)
Helado "helado_menta.svg" "#a5d6a7" "Menta" (
    [string]::Join("", @('<ellipse cx="88" cy="66" rx="7" ry="4" fill="#4e342e" transform="rotate(-20 88 66)"/><ellipse cx="106" cy="58" rx="7" ry="4" fill="#4e342e" transform="rotate(15 106 58)"/><ellipse cx="114" cy="74" rx="7" ry="4" fill="#4e342e" transform="rotate(-10 114 74)"/><ellipse cx="94" cy="78" rx="7" ry="4" fill="#4e342e" transform="rotate(30 94 78)"/>'))
)
Helado "helado_vainilla.svg" "#fff3dc" "Vainilla" (
    [string]::Join("", @('<line x1="84" y1="54" x2="90" y2="72" stroke="#8d6e63" stroke-width="2.2"/><line x1="98" y1="50" x2="104" y2="70" stroke="#8d6e63" stroke-width="2.2"/><line x1="112" y1="56" x2="117" y2="72" stroke="#8d6e63" stroke-width="2.2"/>'))
)
Helado "helado_almendras.svg" "#e3c9a0" "Almendras" (
    [string]::Join("", @('<ellipse cx="88" cy="62" rx="8" ry="5" fill="#a1887f" transform="rotate(-25 88 62)"/><ellipse cx="110" cy="56" rx="8" ry="5" fill="#a1887f" transform="rotate(20 110 56)"/><ellipse cx="118" cy="76" rx="8" ry="5" fill="#a1887f" transform="rotate(-15 118 76)"/><ellipse cx="92" cy="78" rx="8" ry="5" fill="#a1887f" transform="rotate(10 92 78)"/>'))
)

# ---- Conos ----
Cono "cono_vainilla.svg" "#fff3dc" "#f7e0b0" "Cono de vainilla"
Cono "cono_chocolate.svg" "#8d6e63" "#6d4c41" "Cono de chocolate"
Cono "cono_mixto.svg" "#fff3dc" "#8d6e63" "Cono mixto"

# ---- Extras ----
Extra "extra_queso.svg" (
    [string]::Join("", @(
'<path d="M52 120 L100 60 L148 120 Z" fill="#ffca28" stroke="#c79100" stroke-width="3"/>'
'<path d="M52 120 L148 120 L148 132 L52 132 Z" fill="#ffca28" stroke="#c79100" stroke-width="3"/>'
'<circle cx="90" cy="104" r="6" fill="#ffe082"/><circle cx="118" cy="96" r="5" fill="#ffe082"/><circle cx="104" cy="118" r="4" fill="#ffe082"/>'
    ))
) "Queso"
Extra "extra_pasas.svg" (
    [string]::Join("", @(
'<ellipse cx="88" cy="86" rx="16" ry="12" fill="#6d4c41" transform="rotate(-15 88 86)"/>'
'<ellipse cx="116" cy="78" rx="16" ry="12" fill="#5d4037" transform="rotate(20 116 78)"/>'
'<ellipse cx="100" cy="106" rx="16" ry="12" fill="#4e342e" transform="rotate(-5 100 106)"/>'
'<ellipse cx="126" cy="106" rx="15" ry="11" fill="#6d4c41" transform="rotate(10 126 106)"/>'
'<ellipse cx="74" cy="108" rx="15" ry="11" fill="#5d4037" transform="rotate(-20 74 108)"/>'
'<path d="M86 82 q3 -4 6 0 M113 74 q3 -4 6 0" stroke="#d7ccc8" stroke-width="2" fill="none"/>'
    ))
) "Pasas"
Extra "extra_grageas.svg" (
    [string]::Join("", @(
'<circle cx="100" cy="94" r="42" fill="#fff3dc"/>'
'<rect x="78" y="66" width="14" height="6" rx="3" fill="#e6398a" transform="rotate(-20 78 66)"/>'
'<rect x="104" y="60" width="14" height="6" rx="3" fill="#66bb6a" transform="rotate(15 104 60)"/>'
'<rect x="122" y="82" width="14" height="6" rx="3" fill="#ef5350" transform="rotate(35 122 82)"/>'
'<rect x="72" y="94" width="14" height="6" rx="3" fill="#5c6bc0"/>'
'<rect x="100" y="92" width="14" height="6" rx="3" fill="#ffca28" transform="rotate(-30 100 92)"/>'
'<rect x="120" y="104" width="14" height="6" rx="3" fill="#26c6da" transform="rotate(10 120 104)"/>'
'<rect x="82" y="112" width="14" height="6" rx="3" fill="#8d6e63" transform="rotate(25 82 112)"/>'
'<rect x="104" y="118" width="14" height="6" rx="3" fill="#e6398a" transform="rotate(-15 104 118)"/>'
    ))
) "Grageas"
Extra "extra_galletas.svg" (
    [string]::Join("", @(
'<circle cx="100" cy="96" r="42" fill="#d4a25f" stroke="#a9743a" stroke-width="3"/>'
'<circle cx="86" cy="84" r="5" fill="#5d4037"/><circle cx="112" cy="78" r="5" fill="#5d4037"/>'
'<circle cx="122" cy="102" r="5" fill="#5d4037"/><circle cx="94" cy="110" r="5" fill="#5d4037"/>'
'<circle cx="72" cy="104" r="4.5" fill="#5d4037"/><circle cx="106" cy="94" r="4.5" fill="#5d4037"/>'
    ))
) "Galletas"

# ---- Logo ----
@"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120" width="120" height="120">
  <defs>
    <linearGradient id="fondo" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0" stop-color="#e6398a"/><stop offset="1" stop-color="#c2185b"/>
    </linearGradient>
  </defs>
  <rect x="4" y="4" width="112" height="112" rx="28" fill="url(#fondo)"/>
  <!-- cuerpo del monstruo -->
  <path d="M28 96 C22 60 36 44 60 44 C84 44 98 60 92 96 Z" fill="#fff7ec"/>
  <!-- ojitos -->
  <circle cx="47" cy="70" r="7" fill="#5d4037"/>
  <circle cx="73" cy="70" r="7" fill="#5d4037"/>
  <circle cx="49.5" cy="67.5" r="2.2" fill="#fff"/>
  <circle cx="75.5" cy="67.5" r="2.2" fill="#fff"/>
  <!-- sonrisa -->
  <path d="M44 84 Q60 96 76 84" stroke="#5d4037" stroke-width="3.4" fill="none" stroke-linecap="round"/>
  <!-- brazos -->
  <path d="M28 80 Q18 74 20 64" stroke="#fff7ec" stroke-width="6" fill="none" stroke-linecap="round"/>
  <path d="M92 80 Q102 74 100 64" stroke="#fff7ec" stroke-width="6" fill="none" stroke-linecap="round"/>
  <!-- helado en la mano izquierda -->
  <path d="M16 64 L23 78 L30 64 Z" fill="#e8b06a"/>
  <circle cx="23" cy="58" r="8" fill="#fff3dc" stroke="#f0d7a8" stroke-width="1.5"/>
  <!-- cuernitos -->
  <path d="M40 46 Q38 34 46 32" stroke="#fff7ec" stroke-width="5" fill="none" stroke-linecap="round"/>
  <path d="M80 46 Q82 34 74 32" stroke="#fff7ec" stroke-width="5" fill="none" stroke-linecap="round"/>
</svg>
"@ | Set-Content -Path "$Dest\monster_logo.svg" -Encoding UTF8

# ---- Marcador de cliente sin foto ----
@"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120" width="120" height="120">
  <rect x="4" y="4" width="112" height="112" rx="56" fill="#ffeed9" stroke="#eadfce" stroke-width="3"/>
  <circle cx="60" cy="48" r="18" fill="#c8b6ae"/>
  <path d="M28 100 C32 76 46 68 60 68 C74 68 88 76 92 100 Z" fill="#c8b6ae"/>
  <text x="60" y="114" text-anchor="middle" font-family="Segoe UI, Arial" font-size="9" fill="#7a6a62">SIN FOTO</text>
</svg>
"@ | Set-Content -Path "$Dest\cliente_generico.svg" -Encoding UTF8

@"
Carpeta de almacenamiento de las fotografias de perfil de los clientes
(RN-032). Los archivos se generan con nombre seguro FOTO_aaaaMMdd_HHmmss_fff_n.ext
y la referencia se guarda en HEFOT_FOTOGRAFIA (HEFOT_NOMALM / HEFOT_RUTA).
"@ | Set-Content -Path "$Dest\fotos_clientes\LEEME.txt" -Encoding UTF8

Get-ChildItem "$Dest" -Recurse -File | Select-Object FullName, Length | Format-Table -AutoSize
