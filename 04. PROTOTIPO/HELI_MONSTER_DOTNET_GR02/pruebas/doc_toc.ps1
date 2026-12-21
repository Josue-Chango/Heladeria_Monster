$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_SIHM_WEBMONSTER_GR02.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$w.DisplayAlerts = 0
$doc = $w.Documents.Open($docPath)
foreach ($toc in $doc.TablesOfContents) { $toc.Update() | Out-Null }
$doc.Fields.Update() | Out-Null
$doc.Save()
$paginas = $doc.ComputeStatistics(2)
$parrafos = $doc.Paragraphs.Count
$doc.Close($true)
$w.Quit()
"TOC actualizado - paginas: $paginas parrafos: $parrafos"
