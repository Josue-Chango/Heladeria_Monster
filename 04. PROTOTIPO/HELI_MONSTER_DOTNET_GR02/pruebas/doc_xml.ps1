$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$tmp = "$env:TEMP\opencode\docx_work"
Add-Type -AssemblyName System.Drawing

# ---------- 1. Extraer el array $contenido del script anterior ----------
$src = [IO.File]::ReadAllText("04. PROTOTIPO\HELI_MONSTER_DOTNET_GR02\pruebas\doc_rebuild.ps1")
$S1 = 'Título 1'; $S2 = 'Título 2'; $S3 = 'Título 3'; $SN = 'Normal (Web)'; $SD = 'Descripción'
$ini = $src.IndexOf('$contenido = @(')
$mFin = [regex]::Match($src.Substring($ini), '(?m)^\)$')
$bloque = $src.Substring($ini, $mFin.Index + 1)
Invoke-Expression $bloque
"contenido: $($contenido.Count) items"

# ---------- 2. Funciones XML ----------
function EscaparXml([string]$t) {
    return $t.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;')
}
function ParrafoXml($estiloId, [string]$texto) {
    return '<w:p><w:pPr><w:pStyle w:val="' + $estiloId + '"/></w:pPr><w:r><w:t xml:space="preserve">' + (EscaparXml $texto) + '</w:t></w:r></w:p>'
}
function ImagenXml($n, $rid, $cx, $cy) {
    return '<w:p><w:pPr><w:jc w:val="center"/></w:pPr><w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0"><wp:extent cx="' + $cx + '" cy="' + $cy + '"/><wp:effectExtent l="0" t="0" r="0" b="0"/><wp:docPr id="' + (9000 + $n) + '" name="Captura ' + $n + '"/><wp:cNvGraphicFramePr><a:graphicFrameLocks xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" noChangeAspect="1"/></wp:cNvGraphicFramePr><a:graphic xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:nvPicPr><pic:cNvPr id="' + (9000 + $n) + '" name="Captura ' + $n + '"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed="' + $rid + '"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="' + $cx + '" cy="' + $cy + '"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>'
}
$mapaEstilos = @{
    'Título 1' = 'Ttulo1'; 'Título 2' = 'Ttulo2'; 'Título 3' = 'Ttulo3'
    'Normal (Web)' = 'NormalWeb'; 'Descripción' = 'Descripcin'
}

# ---------- 3. Generar el cuerpo nuevo ----------
$cuerpo = New-Object System.Text.StringBuilder
$nImg = 0
$rels = New-Object System.Text.StringBuilder
$CX = 5400000
foreach ($item in $contenido) {
    $estilo = $item[0]
    $texto = $item[1]
    if ($texto.StartsWith('IMAGEN:')) {
        $archivo = $texto.Substring(7).Trim()
        $ruta = Join-Path "$env:TEMP\opencode\caps" $archivo
        if (-not (Test-Path $ruta)) { continue }
        $nImg++
        $nombreMedia = "captura$nImg.png"
        Copy-Item $ruta "$tmp\word\media\$nombreMedia" -Force
        $rid = "rIdHeli$nImg"
        [void]$rels.Append('<Relationship Id="' + $rid + '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/' + $nombreMedia + '"/>')
        $img = [System.Drawing.Image]::FromFile($ruta)
        $cy = [int]($CX * $img.Height / $img.Width)
        $img.Dispose()
        [void]$cuerpo.Append((ImagenXml $nImg $rid $CX $cy))
    } else {
        $estiloId = $mapaEstilos[$estilo]
        if (-not $estiloId) { $estiloId = 'NormalWeb' }
        if ($texto.Trim().Length -eq 0) {
            [void]$cuerpo.Append('<w:p/>')
        } else {
            [void]$cuerpo.Append((ParrafoXml $estiloId $texto))
        }
    }
}
"imagenes en el cuerpo: $nImg"

# ---------- 4. Recortar document.xml: entre el fin del TOC (sdt) y Bibliografia ----------
$doc = [IO.File]::ReadAllText("$tmp\word\document.xml")
$iniSdt = $doc.IndexOf('<w:sdt>')
$finSdt = $doc.IndexOf('</w:sdt>', $iniSdt) + '</w:sdt>'.Length
$posBib = $doc.IndexOf('Bibliograf')
$iniParBib = $doc.LastIndexOf('<w:p ', $posBib)
if ($iniParBib -lt 0 -or $iniParBib -lt $finSdt) { $iniParBib = $doc.LastIndexOf('<w:p>', $posBib) }
"limites XML: sdt termina en $finSdt / parrafo Bibliografia en $iniParBib"
if ($iniParBib -le $finSdt) { throw 'limites XML invalidos' }

$docNuevo = $doc.Substring(0, $finSdt) + $cuerpo.ToString() + $doc.Substring($iniParBib)
[IO.File]::WriteAllText("$tmp\word\document.xml", $docNuevo, (New-Object Text.UTF8Encoding $false))
"document.xml reescrito: $($docNuevo.Length) chars"

# ---------- 5. Relaciones ----------
$relsPath = "$tmp\word\_rels\document.xml.rels"
$tRels = [IO.File]::ReadAllText($relsPath)
if ($rels.Length -gt 0) {
    $tRels = $tRels.Replace('</Relationships>', $rels.ToString() + '</Relationships>')
    [IO.File]::WriteAllText($relsPath, $tRels, (New-Object Text.UTF8Encoding $false))
}
"relaciones agregadas: $nImg"

# ---------- 6. Empaquetar ----------
$salida = "05. DOCUMENTACIÓN\REPORTES_SIHM_WEBMONSTER_GR02.docx"
if (Test-Path $salida) { Remove-Item $salida -Force }
$zipTemp = "$env:TEMP\opencode\salida_docx"
if (Test-Path $zipTemp) { Remove-Item $zipTemp -Force }
Compress-Archive -Path "$tmp\*" -DestinationPath $zipTemp -Force
Copy-Item $zipTemp $salida -Force
"DOCX GENERADO: $salida ($([math]::Round((Get-Item $salida).Length/1KB)) KB)"
