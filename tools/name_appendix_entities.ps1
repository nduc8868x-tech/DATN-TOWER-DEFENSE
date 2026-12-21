$ErrorActionPreference = 'Stop'
$folder = Join-Path $PSScriptRoot '..\GAME_DESIGN_DOCUMENTATION\03_PHU_LUC'
$source = Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_BANG_THONG_SO.docx'
$target = Join-Path $folder 'PHU_LUC_QUAI_BOSS_THAP_HOAN_CHINH.docx'
Copy-Item -LiteralPath $source -Destination $target -Force

$names = @{
 'Campaign|td01'='Quái cầm kiếm'; 'Campaign|td09'='Kiếm sĩ giáp đen'; 'Campaign|td10'='Dơi bóng tối'
 'Campaign|b01'='Boss cây cổ thụ'; 'Campaign|b02'='Boss người đá'; 'Campaign|b03'='Boss vệ binh mặt nạ'; 'Campaign|b04'='Boss người tuyết'
 'Enemies|normal'='Quái rừng cầm chùy'; 'Enemies|runner'='Quái rừng chạy nhanh'
 'MonsterCharacters|monstercharacter_01'='Quái xanh cầm chùy'; 'MonsterCharacters|monstercharacter_02'='Quái giáp cầm kiếm'
 'MonsterCharacters|monstercharacter_03'='Quái xanh cầm kiếm'; 'MonsterCharacters|monstercharacter_04'='Quái mặt nạ cầm chùy'
 'MonsterCharacters|monstercharacter_05'='Quái đen cầm chùy'; 'MonsterCharacters|monstercharacter_06'='Quái xanh cầm gậy'
 'MonsterCharacters|monstercharacter_07'='Quái đội mũ cầm kiếm'; 'MonsterCharacters|monstercharacter_08'='Dơi xám'
 'MonsterCharacters|monstercharacter_09'='Người tuyết'; 'MonsterCharacters|monstercharacter_10'='Quái xanh cầm rìu'
 'MonsterEnemies|monsterenemy_01'='Quái đỏ cầm chĩa'; 'MonsterEnemies|monsterenemy_02'='Quái xác sống'
 'MonsterEnemies|monsterenemy_03'='Bộ xương cầm giáo'; 'MonsterEnemies|monsterenemy_04'='Quái xanh cầm khiên'
 'MonsterEnemies|monsterenemy_05'='Quái tím cầm chĩa'; 'MonsterEnemies|monsterenemy_06'='Quái mặt nạ cầm chùy'
 'MonsterEnemies|monsterenemy_07'='Quái xanh mặc giáp'; 'MonsterEnemies|monsterenemy_08'='Lính đội mũ sắt'
 'MonsterEnemies|monsterenemy_09'='Quái xanh đeo găng'; 'MonsterEnemies|monsterenemy_10'='Kiếm sĩ đội mũ'
 'Monsters|monster_01'='Bọ cạp đỏ'; 'Monsters|monster_02'='Lão quái cầm gậy'
 'Monsters|monster_03'='Quái rừng cầm chùy'; 'Monsters|monster_04'='Lính mũ bạc cầm nỏ'
 'Monsters|monster_05'='Quái đội mũ cầm đá'; 'Monsters|monster_06'='Cung thủ áo nâu'
 'Monsters|monster_07'='Quái xanh cầm chùy'; 'Monsters|monster_08'='Quái xám cầm kiếm cong'
 'Monsters|monster_09'='Quái mặt nạ trắng'; 'Monsters|monster_10'='Kiếm sĩ mắt đỏ'
}
$bossNames = @{ 'BG2'='Boss khổng lồ tinh thể'; 'BG3'='Boss người đá'; 'BG4'='Boss vệ binh mặt nạ'; 'BG5'='Boss kiếm sĩ giáp đen'; 'BG6'='Boss vệ binh mặt nạ'; 'BG7'='Boss người tuyết'; 'BG8'='Boss cây cổ thụ'; 'BG9'='Boss người đá' }
$roles = @{ 'normal'='Quái thường'; 'runner'='Quái chạy nhanh'; 'armored'='Quái giáp' }
$towerNames = @{ 'arrow'='Tháp cung'; 'barracks'='Doanh trại'; 'magic'='Tháp phép'; 'rock'='Tháp đá'; 'fire'='Tháp lửa'; 'ice'='Tháp băng'; 'lightning'='Tháp sét' }

function Get-Text($node, $ns) { [string]::Concat(@($node.SelectNodes('.//w:t',$ns)|ForEach-Object { $_.InnerText })) }
function Set-Text($node, $ns, [string]$text) {
    $parts=$node.SelectNodes('.//w:t',$ns)
    if ($parts.Count -eq 0) { throw 'Paragraph has no text node' }
    $parts[0].InnerText=$text
    for ($i=1;$i -lt $parts.Count;$i++){$parts[$i].InnerText=''}
}

Add-Type -AssemblyName System.IO.Compression
$z=[System.IO.Compression.ZipFile]::Open($target,[System.IO.Compression.ZipArchiveMode]::Update)
try {
    $entry=$z.GetEntry('word/document.xml');$reader=[System.IO.StreamReader]::new($entry.Open())
    try {[xml]$xml=$reader.ReadToEnd()}finally{$reader.Close()}
    $ns=[System.Xml.XmlNamespaceManager]::new($xml.NameTable)
    $ns.AddNamespace('w','http://schemas.openxmlformats.org/wordprocessingml/2006/main')
    $section='';$current='';$renamed=0;$captions=0
    foreach($node in $xml.SelectNodes('//w:body/w:p',$ns)){
        $style=$node.SelectSingleNode('./w:pPr/w:pStyle',$ns)
        $styleName=if($style){$style.GetAttribute('val',$ns.LookupNamespace('w'))}else{''}
        $text=Get-Text $node $ns
        if($styleName -eq 'Heading1'){$section=$text;$current='';continue}
        if($section -match '^4\. THÁP'){
            if($styleName -eq 'Heading2' -and $text -match '^\d+\.\s+(\w+)\s+—\s+(\w+)$'){
                $id=$Matches[1];$zone=$Matches[2]
                if(-not $towerNames.ContainsKey($id)){throw "Unknown tower $id"}
                $current=if($zone -match '^BG(\d+)$'){"$($towerNames[$id]) — màn $($Matches[1])"}else{$towerNames[$id]}
                Set-Text $node $ns $current;$renamed++
            }elseif($current -and $text -match '^Hình P\.\d+\. Tạo hình tháp '){
                $prefix=[regex]::Match($text,'^Hình P\.\d+\.').Value
                Set-Text $node $ns "$prefix $current.";$captions++
            }
            continue
        }
        if($styleName -eq 'Heading3'){
            $id='';$zone=''
            if($text -eq 'Quái cầm kiếm (mã TD01)'){$id='td01';$zone='Campaign'}
            elseif($text -match '^([^—]+)\s+—\s+(.+)$'){$id=$Matches[1].Trim();$zone=$Matches[2].Trim()}
            if(-not $id){throw "Unknown entity heading $text"}
            $key="$zone|$id"
            if($names.ContainsKey($key)){$current=$names[$key]}
            elseif($zone -match '^BG(\d+)$'){
                $level=$Matches[1]
                if($id -eq 'boss'){$current="$($bossNames[$zone]) — màn $level"}
                elseif($roles.ContainsKey($id)){$current="$($roles[$id]) — màn $level"}
                else {throw "Unknown BG role $id"}
            }else {throw "Missing name for $key"}
            Set-Text $node $ns $current;$renamed++
        }elseif($current -and $text -match '^Hình P\.\d+\. '){
            $prefix=[regex]::Match($text,'^Hình P\.\d+\.').Value
            Set-Text $node $ns "$prefix $current trong trò chơi.";$captions++
        }
    }
    if($renamed -ne 108 -or $captions -ne 108){throw "Expected 108 entities/captions; got $renamed/$captions"}
    $entry.Delete();$new=$z.CreateEntry('word/document.xml',[System.IO.Compression.CompressionLevel]::Optimal)
    $writer=[System.IO.StreamWriter]::new($new.Open(),[System.Text.UTF8Encoding]::new($false))
    try{$xml.Save($writer)}finally{$writer.Close()}
    Write-Output "Renamed $renamed entities and $captions captions."
    Write-Output $target
}finally{$z.Dispose()}
