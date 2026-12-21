Add-Type -AssemblyName System.Drawing
$folder = Join-Path $PSScriptRoot '..\GAME_DESIGN_DOCUMENTATION\03_PHU_LUC\hinh_so_do'
$filter = if ($args.Count -gt 0 -and $args[0] -eq 'boss') { 'enemy_Levels_*_boss_asset.png' } else { 'enemy_Enemies_*_asset.png' }
$files = Get-ChildItem -LiteralPath $folder -Filter $filter | Sort-Object Name
$width=1000; $cellW=200; $cellH=190; $columns=5; $rows=[int][Math]::Ceiling($files.Count/$columns)
$bmp=[System.Drawing.Bitmap]::new($width,$rows*$cellH)
$g=[System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::White)
$font=[System.Drawing.Font]::new('Arial',9)
$brush=[System.Drawing.Brushes]::Black
for($i=0;$i -lt $files.Count;$i++){
    $col=$i%$columns;$row=[int][Math]::Floor($i/$columns);$x=$col*$cellW;$y=$row*$cellH
    $im=[System.Drawing.Image]::FromFile($files[$i].FullName)
    try {$g.DrawImage($im,$x+20,$y+5,160,145)} finally {$im.Dispose()}
    $label=$files[$i].BaseName.Replace('enemy_Enemies_','').Replace('_EnemyData_',' ').Replace('_asset','')
    $g.DrawString($label,$font,$brush,([System.Drawing.RectangleF]::new($x+5,$y+153,190,35)))
}
$out=Join-Path $folder $(if ($filter -like '*Levels*') {'boss_contact_sheet.png'} else {'enemy_contact_sheet.png'})
$bmp.Save($out,[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$bmp.Dispose();Write-Output $out
