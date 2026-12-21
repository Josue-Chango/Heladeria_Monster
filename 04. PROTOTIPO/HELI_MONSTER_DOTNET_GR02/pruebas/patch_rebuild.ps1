$f = "04. PROTOTIPO\HELI_MONSTER_DOTNET_GR02\pruebas\doc_rebuild.ps1"
$t = [IO.File]::ReadAllText($f, [Text.Encoding]::UTF8)
$t = $t.Replace('$w.Visible = $false', '$w.Visible = $true')
$t = $t.Replace('$doc = $w.Documents.Open($docPath)', '$doc = $w.Documents.Open($docPath, $false, $false)')
$t = $t.Replace('"limites: ultima TDC=$finTDC Bibliografia=$iniBibliografia total=$($doc.Paragraphs.Count)"', '"limites: ultima TDC=$finTDC Bibliografia=$iniBibliografia total=$($doc.Paragraphs.Count)"; [IO.File]::WriteAllText("$env:TEMP\opencode\reb_fase1.txt", "ok")')
$t = $t.Replace("'cuerpo eliminado'", "'cuerpo eliminado'; [IO.File]::WriteAllText('$env:TEMP\opencode\reb_fase2.txt', 'ok')")
$t = $t.Replace('"contenido insertado: $total parrafos"', '"contenido insertado: $total parrafos"; [IO.File]::WriteAllText("$env:TEMP\opencode\reb_fase3.txt", "ok")')
$t = $t.Replace('"imagenes insertadas: $insertadas"', '"imagenes insertadas: $insertadas"; [IO.File]::WriteAllText("$env:TEMP\opencode\reb_fase4.txt", "ok")')
$t = $t.Replace('$doc.Save()', '$doc.SaveAs2((Resolve-Path "05. DOCUMENTACION").Path + "\REPORTES_SIHM_WEBMONSTER_GR02.docx")')
[IO.File]::WriteAllText($f, $t, (New-Object Text.UTF8Encoding $true))
"patch ok"
