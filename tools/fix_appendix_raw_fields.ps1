$ErrorActionPreference = 'Stop'
$folder = Join-Path $PSScriptRoot '..\GAME_DESIGN_DOCUMENTATION\03_PHU_LUC'
$source = Join-Path $folder 'PHU_LUC_QUAI_THUONG_BOSS_THAP_PHAN_CAP.docx'
$target = Join-Path $folder 'PHU_LUC_QUAI_THUONG_BOSS_THAP_DIEN_GIAI.docx'
Copy-Item -LiteralPath $source -Destination $target -Force

Add-Type -AssemblyName System.IO.Compression
$archive = [System.IO.Compression.ZipFile]::Open($target, [System.IO.Compression.ZipArchiveMode]::Update)
try {
    $entry = $archive.GetEntry('word/document.xml')
    $reader = [System.IO.StreamReader]::new($entry.Open())
    try { $content = $reader.ReadToEnd() } finally { $reader.Close() }
    [xml]$xml = $content
    $ns = [System.Xml.XmlNamespaceManager]::new($xml.NameTable)
    $ns.AddNamespace('w', 'http://schemas.openxmlformats.org/wordprocessingml/2006/main')
    $changed = 0
    foreach ($paragraph in $xml.SelectNodes('//w:body/w:p', $ns)) {
        $nodes = $paragraph.SelectNodes('.//w:t', $ns)
        if ($nodes.Count -eq 0) { continue }
        $text = [string]::Concat(@($nodes | ForEach-Object { $_.InnerText }))
        $new = $text
        $new = $new.Replace('1. td01 — Campaign', 'Quái cầm kiếm (mã TD01)')
        $new = $new.Replace('td01 — Campaign', 'Quái cầm kiếm (mã TD01)')
        $new = $new.Replace('Tạo hình td01 trong nhóm Campaign.', 'Quái cầm kiếm trong chế độ chiến dịch.')
        $new = $new.Replace('Lọt căn cứ khiến thua ngay: 0.', 'Quái lọt căn cứ không làm màn chơi thua ngay; căn cứ mất máu theo chỉ số ở bảng.')
        $new = $new.Replace('Lọt căn cứ khiến thua ngay: 1.', 'Nếu quái lọt căn cứ, màn chơi thua ngay.')
        $new = $new.Replace('Sát thương tối thiểu sau giáp: 1.', 'Sau khi trừ giáp, sát thương được làm tròn xuống; mỗi đòn đánh hợp lệ vẫn gây ít nhất 1 sát thương.')
        $new = $new.Replace('Sát thương tối thiểu sau giáp: 0.', 'Sau khi trừ giáp, sát thương được làm tròn đến số nguyên gần nhất; mỗi đòn đánh hợp lệ vẫn gây ít nhất 1 sát thương.')
        $new = [regex]::Replace($new, 'Thưởng theo đợt mở đầu: ([0-9a-fA-F]+)\.', {
            param($m)
            $bytes = [Convert]::FromHexString($m.Groups[1].Value)
            if ($bytes.Length % 4 -ne 0) { return $m.Value }
            $parts = @()
            for ($i=0; $i -lt $bytes.Length; $i+=4) {
                $wave = [int]($i/4)+1
                $parts += ('đợt {0}: {1} vàng' -f $wave, [BitConverter]::ToInt32($bytes, $i))
            }
            return 'Thưởng khi tiêu diệt ở ' + ($parts -join '; ') + '. Các đợt sau dùng mức thưởng cơ bản trong bảng.'
        })
        if ($new -ne $text) {
            $nodes[0].InnerText = $new
            for ($i=1; $i -lt $nodes.Count; $i++) { $nodes[$i].InnerText = '' }
            $changed++
        }
    }
    $entry.Delete()
    $newEntry = $archive.CreateEntry('word/document.xml', [System.IO.Compression.CompressionLevel]::Optimal)
    $writer = [System.IO.StreamWriter]::new($newEntry.Open(), [System.Text.UTF8Encoding]::new($false))
    try { $xml.Save($writer) } finally { $writer.Close() }
    Write-Output ('Updated paragraphs: {0}' -f $changed)
    Write-Output $target
} finally { $archive.Dispose() }
