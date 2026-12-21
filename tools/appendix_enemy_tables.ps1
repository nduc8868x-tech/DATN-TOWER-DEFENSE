$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$folder = Join-Path $root 'GAME_DESIGN_DOCUMENTATION\03_PHU_LUC'
$source = Join-Path $folder 'PHU_LUC_QUAI_THUONG_BOSS_THAP_DIEN_GIAI.docx'
$target = Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_BANG_THONG_SO.docx'
Copy-Item -LiteralPath $source -Destination $target -Force

$assets = @{}
Get-ChildItem -LiteralPath (Join-Path $root 'Assets\_GAME\Data') -Filter 'EnemyData_*.asset' -Recurse -File | ForEach-Object {
    $raw = Get-Content -LiteralPath $_.FullName -Raw -Encoding utf8
    if ($raw -match '(?m)^\s*enemyId:\s*(\S+)') {
        $key = ($_.Directory.Name + '|' + $Matches[1]).ToLowerInvariant()
        $assets[$key] = $raw
    }
}

function Field([string]$raw, [string]$name) {
    $match = [regex]::Match($raw, '(?m)^[ \t]*' + [regex]::Escape($name) + ':[ \t]*([^\r\n]*)')
    if ($match.Success) { return $match.Groups[1].Value.Trim() }
    return ''
}
function NodeText($node, $ns) {
    return [string]::Concat(@($node.SelectNodes('.//w:t', $ns) | ForEach-Object { $_.InnerText }))
}
function Cell([xml]$xml, $ns, [string]$label, [int]$width) {
    $c = $xml.CreateElement('w', 'tc', $ns.LookupNamespace('w'))
    $cp = $xml.CreateElement('w', 'tcPr', $ns.LookupNamespace('w'))
    $cw = $xml.CreateElement('w', 'tcW', $ns.LookupNamespace('w'))
    [void]$cw.SetAttribute('w', $ns.LookupNamespace('w'), [string]$width)
    [void]$cw.SetAttribute('type', $ns.LookupNamespace('w'), 'dxa')
    [void]$cp.AppendChild($cw); [void]$c.AppendChild($cp)
    $p = $xml.CreateElement('w', 'p', $ns.LookupNamespace('w'))
    $r = $xml.CreateElement('w', 'r', $ns.LookupNamespace('w'))
    $t = $xml.CreateElement('w', 't', $ns.LookupNamespace('w'))
    $t.InnerText = $label
    [void]$r.AppendChild($t); [void]$p.AppendChild($r); [void]$c.AppendChild($p)
    return $c
}
function Row([xml]$xml, $ns, [string]$key, [string]$value) {
    $r = $xml.CreateElement('w', 'tr', $ns.LookupNamespace('w'))
    [void]$r.AppendChild((Cell $xml $ns $key 3500))
    [void]$r.AppendChild((Cell $xml $ns $value 5000))
    return $r
}

Add-Type -AssemblyName System.IO.Compression
$archive = [System.IO.Compression.ZipFile]::Open($target, [System.IO.Compression.ZipArchiveMode]::Update)
try {
    $entry = $archive.GetEntry('word/document.xml')
    $reader = [System.IO.StreamReader]::new($entry.Open())
    try { [xml]$xml = $reader.ReadToEnd() } finally { $reader.Close() }
    $ns = [System.Xml.XmlNamespaceManager]::new($xml.NameTable)
    $ns.AddNamespace('w', 'http://schemas.openxmlformats.org/wordprocessingml/2006/main')
    $body = $xml.SelectSingleNode('//w:body', $ns)
    $current = ''
    $done = 0
    $remove = [System.Collections.Generic.List[System.Xml.XmlNode]]::new()
    foreach ($node in @($body.ChildNodes)) {
        if ($node.LocalName -eq 'p') {
            $style = $node.SelectSingleNode('./w:pPr/w:pStyle', $ns)
            $text = NodeText $node $ns
            if ($style -and $style.GetAttribute('val', $ns.LookupNamespace('w')) -eq 'Heading3') {
                $current = $text
            } elseif ($style -and $style.GetAttribute('val', $ns.LookupNamespace('w')) -in @('Heading1','Heading2')) {
                $current = ''
            }
            if ($text -match '^(Quái lọt căn cứ|Nếu quái lọt căn cứ|Lọt căn cứ khiến thua ngay)') {
                $remove.Add($node)
            }
            continue
        }
        if ($node.LocalName -ne 'tbl' -or -not $current) { continue }
        $first = $node.SelectSingleNode('./w:tr[1]/w:tc[1]', $ns)
        if (-not $first -or (NodeText $first $ns) -ne 'Máu tối đa') { continue }
        $key = ''
        if ($current -match '^Quái cầm kiếm \(mã TD01\)') { $key = 'campaign|td01' }
        elseif ($current -match '^([^—]+)\s+—\s+(.+)$') { $key = ($Matches[2].Trim() + '|' + $Matches[1].Trim()).ToLowerInvariant() }
        if (-not $assets.ContainsKey($key)) { throw "Không tìm thấy dữ liệu: $current / $key" }
        $raw = $assets[$key]
        $reward = Field $raw 'bounty'
        $hex = Field $raw 'openingWaveBounties'
        $early = 'Theo mức thưởng cơ bản'
        if ($hex) {
            $bytes = [Convert]::FromHexString($hex)
            if ($bytes.Length % 4 -ne 0) { throw "Dữ liệu thưởng không hợp lệ: $key" }
            $parts = @()
            for ($i=0; $i -lt $bytes.Length; $i+=4) {
                $parts += ('Đợt {0}: {1} vàng' -f ([int]($i/4)+1), [BitConverter]::ToInt32($bytes,$i))
            }
            $early = ($parts -join '; ') + '; các đợt sau: ' + $reward + ' vàng'
        }
        $defeat = if ((Field $raw 'defeatOnEscape') -eq '1') { 'Có' } else { 'Không' }
        $rounding = if ((Field $raw 'floorDamageAfterArmor') -eq '1') { 'Làm tròn xuống' } else { 'Làm tròn gần nhất' }
        $leak = if ($defeat -eq 'Có') { 'Không áp dụng: màn chơi thua ngay' } else { Field $raw 'leakDamage' }
        $rows = @(
            @('Thông số','Giá trị'),
            @('Mã dữ liệu', ($key.Split('|')[-1].ToUpperInvariant())),
            @('Máu tối đa', (Field $raw 'maxHP')),
            @('Tốc độ di chuyển', ((Field $raw 'speed').Replace('.', ','))),
            @('Giáp', ((Field $raw 'armor').Replace('.', ','))),
            @('Vàng thưởng cơ bản', $reward),
            @('Máu căn cứ mất nếu quái lọt', $leak),
            @('Lọt căn cứ khiến thua ngay', $defeat),
            @('Làm tròn sát thương sau giáp', $rounding),
            @('Thưởng ở các đợt đầu', $early)
        )
        $new = $xml.CreateElement('w', 'tbl', $ns.LookupNamespace('w'))
        $properties = $xml.CreateElement('w', 'tblPr', $ns.LookupNamespace('w'))
        $tableWidth = $xml.CreateElement('w', 'tblW', $ns.LookupNamespace('w'))
        [void]$tableWidth.SetAttribute('w', $ns.LookupNamespace('w'), '8500')
        [void]$tableWidth.SetAttribute('type', $ns.LookupNamespace('w'), 'dxa')
        [void]$properties.AppendChild($tableWidth)
        $layout = $xml.CreateElement('w', 'tblLayout', $ns.LookupNamespace('w'))
        [void]$layout.SetAttribute('type', $ns.LookupNamespace('w'), 'fixed')
        [void]$properties.AppendChild($layout)
        $borders = $xml.CreateElement('w', 'tblBorders', $ns.LookupNamespace('w'))
        foreach ($side in @('top','left','bottom','right','insideH','insideV')) {
            $border = $xml.CreateElement('w', $side, $ns.LookupNamespace('w'))
            [void]$border.SetAttribute('val', $ns.LookupNamespace('w'), 'single')
            [void]$border.SetAttribute('sz', $ns.LookupNamespace('w'), '4')
            [void]$borders.AppendChild($border)
        }
        [void]$properties.AppendChild($borders); [void]$new.AppendChild($properties)
        $grid = $xml.CreateElement('w', 'tblGrid', $ns.LookupNamespace('w'))
        foreach ($width in @(3500,5000)) {
            $col = $xml.CreateElement('w', 'gridCol', $ns.LookupNamespace('w'))
            [void]$col.SetAttribute('w', $ns.LookupNamespace('w'), [string]$width)
            [void]$grid.AppendChild($col)
        }
        [void]$new.AppendChild($grid)
        foreach ($pair in $rows) { [void]$new.AppendChild((Row $xml $ns $pair[0] $pair[1])) }
        [void]$body.ReplaceChild($new, $node)
        $done++
    }
    foreach ($node in $remove) { [void]$body.RemoveChild($node) }
    if ($done -ne 71) { throw "Dự kiến 71 bảng quái, đã đổi $done" }
    $entry.Delete()
    $newEntry = $archive.CreateEntry('word/document.xml', [System.IO.Compression.CompressionLevel]::Optimal)
    $writer = [System.IO.StreamWriter]::new($newEntry.Open(), [System.Text.UTF8Encoding]::new($false))
    try { $xml.Save($writer) } finally { $writer.Close() }
    Write-Output "Updated $done enemy tables; removed $($remove.Count) repeated notes."
    Write-Output $target
} finally { $archive.Dispose() }
