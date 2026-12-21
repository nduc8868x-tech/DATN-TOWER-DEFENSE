$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot '..\GAME_DESIGN_DOCUMENTATION\03_PHU_LUC'
$source=Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_HOAN_CHINH.docx'
$target=Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_GON.docx'
Copy-Item -LiteralPath $source -Destination $target -Force

function Element([xml]$xml,$ns,[string]$name){$xml.CreateElement('w',$name,$ns.LookupNamespace('w'))}
function TextOf($node,$ns){[string]::Concat(@($node.SelectNodes('.//w:t',$ns)|ForEach-Object {$_.InnerText}))}
function Cell([xml]$xml,$ns,[string]$value,[int]$width,[bool]$bold){
    $cell=Element $xml $ns 'tc';$pr=Element $xml $ns 'tcPr';$cw=Element $xml $ns 'tcW'
    [void]$cw.SetAttribute('w',$ns.LookupNamespace('w'),[string]$width)
    [void]$cw.SetAttribute('type',$ns.LookupNamespace('w'),'dxa')
    [void]$pr.AppendChild($cw)
    if($bold){$sh=Element $xml $ns 'shd';[void]$sh.SetAttribute('fill',$ns.LookupNamespace('w'),'EAE6DD');[void]$pr.AppendChild($sh)}
    [void]$cell.AppendChild($pr)
    $p=Element $xml $ns 'p';$pp=Element $xml $ns 'pPr';$spacing=Element $xml $ns 'spacing'
    [void]$spacing.SetAttribute('before',$ns.LookupNamespace('w'),'0')
    [void]$spacing.SetAttribute('after',$ns.LookupNamespace('w'),'0')
    [void]$spacing.SetAttribute('line',$ns.LookupNamespace('w'),'220')
    [void]$spacing.SetAttribute('lineRule',$ns.LookupNamespace('w'),'auto')
    [void]$pp.AppendChild($spacing);[void]$p.AppendChild($pp)
    $r=Element $xml $ns 'r';$rp=Element $xml $ns 'rPr';$font=Element $xml $ns 'rFonts'
    [void]$font.SetAttribute('ascii',$ns.LookupNamespace('w'),'Times New Roman')
    [void]$font.SetAttribute('hAnsi',$ns.LookupNamespace('w'),'Times New Roman')
    [void]$rp.AppendChild($font)
    $sz=Element $xml $ns 'sz';[void]$sz.SetAttribute('val',$ns.LookupNamespace('w'),'19');[void]$rp.AppendChild($sz)
    if($bold){[void]$rp.AppendChild((Element $xml $ns 'b'))}
    [void]$r.AppendChild($rp);$t=Element $xml $ns 't';$t.InnerText=$value
    [void]$r.AppendChild($t);[void]$p.AppendChild($r);[void]$cell.AppendChild($p)
    return $cell
}
function Row([xml]$xml,$ns,[string[]]$values,[bool]$header){
    $row=Element $xml $ns 'tr';$widths=@(700,6400,1400)
    for($i=0;$i -lt 3;$i++){[void]$row.AppendChild((Cell $xml $ns $values[$i] $widths[$i] $header))}
    return $row
}

Add-Type -AssemblyName System.IO.Compression
$z=[System.IO.Compression.ZipFile]::Open($target,[System.IO.Compression.ZipArchiveMode]::Update)
try{
    $entry=$z.GetEntry('word/document.xml');$reader=[System.IO.StreamReader]::new($entry.Open())
    try{[xml]$xml=$reader.ReadToEnd()}finally{$reader.Close()}
    $ns=[System.Xml.XmlNamespaceManager]::new($xml.NameTable)
    $ns.AddNamespace('w','http://schemas.openxmlformats.org/wordprocessingml/2006/main')
    $body=$xml.SelectSingleNode('//w:body',$ns)
    $section='';$count=0;$removed=0;$resized=0
    foreach($node in @($body.ChildNodes)){
        if($node.LocalName -eq 'p'){
            $style=$node.SelectSingleNode('./w:pPr/w:pStyle',$ns)
            if($style -and $style.GetAttribute('val',$ns.LookupNamespace('w')) -eq 'Heading1'){$section=TextOf $node $ns}
            if($section -match '^4\. THÁP' -and $node.SelectSingleNode('.//w:drawing',$ns)){
                $extent=$node.SelectSingleNode('.//*[local-name()="extent"]')
                if($extent){
                    $cx=[long]$extent.GetAttribute('cx');$cy=[long]$extent.GetAttribute('cy')
                    [void]$extent.SetAttribute('cx',[string][long][Math]::Round($cx*0.78))
                    [void]$extent.SetAttribute('cy',[string][long][Math]::Round($cy*0.78))
                    $resized++
                }
            }
            continue
        }
        if($node.LocalName -ne 'tbl' -or $section -notmatch '^4\. THÁP'){continue}
        $first=$node.SelectSingleNode('./w:tr[1]/w:tc[1]',$ns)
        if(-not $first -or (TextOf $first $ns) -ne 'Cấp'){continue}
        $oldRows=@($node.SelectNodes('./w:tr',$ns))
        $new=Element $xml $ns 'tbl';$pr=Element $xml $ns 'tblPr'
        $style=Element $xml $ns 'tblStyle';[void]$style.SetAttribute('val',$ns.LookupNamespace('w'),'TableGrid');[void]$pr.AppendChild($style)
        $tw=Element $xml $ns 'tblW';[void]$tw.SetAttribute('w',$ns.LookupNamespace('w'),'8500');[void]$tw.SetAttribute('type',$ns.LookupNamespace('w'),'dxa');[void]$pr.AppendChild($tw)
        $layout=Element $xml $ns 'tblLayout';[void]$layout.SetAttribute('type',$ns.LookupNamespace('w'),'fixed');[void]$pr.AppendChild($layout)
        [void]$new.AppendChild($pr)
        $grid=Element $xml $ns 'tblGrid'
        foreach($width in @(700,6400,1400)){$col=Element $xml $ns 'gridCol';[void]$col.SetAttribute('w',$ns.LookupNamespace('w'),[string]$width);[void]$grid.AppendChild($col)}
        [void]$new.AppendChild($grid)
        [void]$new.AppendChild((Row $xml $ns @('Cấp','Chỉ số chiến đấu','Giá (vàng)') $true))
        foreach($oldRow in $oldRows|Select-Object -Skip 1){
            $v=@($oldRow.SelectNodes('./w:tc',$ns)|ForEach-Object {TextOf $_ $ns})
            if($v.Count -ne 7){throw "Expected seven tower values: $($v.Count)"}
            $detail=('Sát thương {0}; nhịp bắn {1} giây; tầm {2}; tốc độ đạn {3}; bán kính {4}' -f $v[1],$v[2].Replace('.',','),$v[3].Replace('.',','),$v[4].Replace('.',','),$v[5].Replace('.',','))
            [void]$new.AppendChild((Row $xml $ns @($v[0],$detail,$v[6]) $false))
        }
        $next=$node.NextSibling
        [void]$body.ReplaceChild($new,$node)
        if($next -and $next.LocalName -eq 'p' -and -not (TextOf $next $ns) -and -not $next.SelectSingleNode('.//w:drawing',$ns)){
            [void]$body.RemoveChild($next);$removed++
        }
        $count++
    }
    if($count -ne 37 -or $resized -ne 37){throw "Expected 37 towers, got $count tables and $resized images"}
    $entry.Delete();$newEntry=$z.CreateEntry('word/document.xml',[System.IO.Compression.CompressionLevel]::Optimal)
    $writer=[System.IO.StreamWriter]::new($newEntry.Open(),[System.Text.UTF8Encoding]::new($false))
    try{$xml.Save($writer)}finally{$writer.Close()}
    Write-Output "Compacted $count tower tables; resized $resized images; removed $removed empty paragraphs."
    Write-Output $target
}finally{$z.Dispose()}
