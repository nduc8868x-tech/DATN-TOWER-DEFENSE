$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot '..\GAME_DESIGN_DOCUMENTATION\03_PHU_LUC'
$source=Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_HOAN_CHINH.docx'
$target=Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_BANG_NGANG.docx'
Copy-Item -LiteralPath $source -Destination $target -Force
Add-Type -AssemblyName System.IO.Compression
$zip=[System.IO.Compression.ZipFile]::Open($target,[System.IO.Compression.ZipArchiveMode]::Update)
try {
    $entry=$zip.GetEntry('word/document.xml');$reader=[System.IO.StreamReader]::new($entry.Open())
    try {[xml]$xml=$reader.ReadToEnd()}finally{$reader.Close()}
    $ns=[System.Xml.XmlNamespaceManager]::new($xml.NameTable)
    $ns.AddNamespace('w','http://schemas.openxmlformats.org/wordprocessingml/2006/main')
    $uri=$ns.LookupNamespace('w')
    function Text($node) { [string]::Concat(@($node.SelectNodes('.//w:t',$ns)|ForEach-Object {$_.InnerText})) }
    function Element([string]$name) { $xml.CreateElement('w',$name,$uri) }
    function Cell([string]$value,[int]$width,[bool]$header) {
        $cell=Element 'tc';$pr=Element 'tcPr';$w=Element 'tcW'
        [void]$w.SetAttribute('w',$uri,[string]$width);[void]$w.SetAttribute('type',$uri,'dxa')
        [void]$pr.AppendChild($w)
        [void]$cell.AppendChild($pr)
        $p=Element 'p';$run=Element 'r';$rp=Element 'rPr'
        $font=Element 'rFonts';[void]$font.SetAttribute('ascii',$uri,'Times New Roman');[void]$font.SetAttribute('hAnsi',$uri,'Times New Roman');[void]$rp.AppendChild($font)
        $size=Element 'sz';[void]$size.SetAttribute('val',$uri,'20');[void]$rp.AppendChild($size)
        if($header){[void]$rp.AppendChild((Element 'b'))}
        [void]$run.AppendChild($rp)
        $t=Element 't';$t.InnerText=$value;[void]$run.AppendChild($t);[void]$p.AppendChild($run);[void]$cell.AppendChild($p)
        return $cell
    }
    $widths=@(750,950,750,800,1700,3550)
    $headers=@('Máu','Tốc độ','Giáp','Vàng','Lọt căn cứ','Thưởng khi tiêu diệt theo đợt')
    $body=$xml.SelectSingleNode('//w:body',$ns);$count=0
    foreach($old in @($body.SelectNodes('./w:tbl',$ns))){
        $rows=$old.SelectNodes('./w:tr',$ns)
        if($rows.Count -lt 2){continue}
        $first=Text $rows[0].SelectSingleNode('./w:tc[1]',$ns)
        if($first -ne 'Thông số'){continue}
        $data=@{}
        foreach($row in $rows){$cells=$row.SelectNodes('./w:tc',$ns);if($cells.Count -eq 2){$data[(Text $cells[0])]=Text $cells[1]}}
        $leak=if($data['Lọt căn cứ khiến thua ngay'] -eq 'Có'){'Thua ngay'}else{'Mất '+$data['Máu căn cứ mất nếu quái lọt']+' máu'}
        $reward=$data['Thưởng ở các đợt đầu']
        $reward=$reward.Replace('Theo mức thưởng cơ bản',($data['Vàng thưởng cơ bản']+' vàng'))
        $reward=$reward.Replace('; các đợt sau:','; sau:')
        $values=@($data['Máu tối đa'],$data['Tốc độ di chuyển'],$data['Giáp'],$data['Vàng thưởng cơ bản'],$leak,$reward)
        $new=Element 'tbl';$pr=Element 'tblPr'
        $w=Element 'tblW';[void]$w.SetAttribute('w',$uri,'8500');[void]$w.SetAttribute('type',$uri,'dxa');[void]$pr.AppendChild($w)
        $layout=Element 'tblLayout';[void]$layout.SetAttribute('type',$uri,'fixed');[void]$pr.AppendChild($layout)
        $borders=Element 'tblBorders'
        foreach($side in @('top','left','bottom','right','insideH','insideV')){$b=Element $side;[void]$b.SetAttribute('val',$uri,'single');[void]$b.SetAttribute('sz',$uri,'4');[void]$borders.AppendChild($b)}
        [void]$pr.AppendChild($borders);[void]$new.AppendChild($pr)
        $grid=Element 'tblGrid';foreach($width in $widths){$gc=Element 'gridCol';[void]$gc.SetAttribute('w',$uri,[string]$width);[void]$grid.AppendChild($gc)};[void]$new.AppendChild($grid)
        $headerRow=Element 'tr';$valueRow=Element 'tr'
        for($i=0;$i -lt $headers.Count;$i++){[void]$headerRow.AppendChild((Cell $headers[$i] $widths[$i] $true));[void]$valueRow.AppendChild((Cell $values[$i] $widths[$i] $false))}
        [void]$new.AppendChild($headerRow);[void]$new.AppendChild($valueRow)
        [void]$body.ReplaceChild($new,$old);$count++
    }
    if($count -ne 71){throw "Dự kiến 71 bảng quái, đã đổi $count"}
    $entry.Delete();$replacement=$zip.CreateEntry('word/document.xml',[System.IO.Compression.CompressionLevel]::Optimal)
    $writer=[System.IO.StreamWriter]::new($replacement.Open(),[System.Text.UTF8Encoding]::new($false))
    try{$xml.Save($writer)}finally{$writer.Close()}
    Write-Output "Converted $count enemy tables to horizontal layout."
    Write-Output $target
}finally{$zip.Dispose()}
