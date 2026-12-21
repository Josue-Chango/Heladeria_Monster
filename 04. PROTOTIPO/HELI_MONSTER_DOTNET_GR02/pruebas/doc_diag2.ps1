$ErrorActionPreference = "Stop"
$docPath = (Resolve-Path "05. DOCUMENTACIÓN\REPORTES_DOTNET_SQL_GR02_ACTUALIZADO.docx").Path
$w = New-Object -ComObject Word.Application
$w.Visible = $false
$doc = $w.Documents.Open($docPath, $false, $true)
$i = 0
foreach ($p in $doc.Paragraphs) {
    $i++
    $est = $p.Range.ParagraphStyle.NameLocal
    if ($est -like 'T*tulo 1' -or $est -like 'Heading 1' -or $est -like 'T*tulo*') {
        $t = $p.Range.Text.Trim()
        if ($t.Length -gt 0) { "[$i][$est] $t" }
    }
}
$doc.Close($false)
$w.Quit()
