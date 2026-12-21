$ErrorActionPreference = 'Stop'

$project = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$output = $PSScriptRoot
$menuBackground = Join-Path $project 'Assets\_GAME\Art\UI\PNG\menu\bg.png'
$logo = Join-Path $project 'Assets\_GAME\Art\UI\PNG\menu\logo.png'
$camp = Join-Path $project 'Docs\Validation\FullGameTest\Screenshots\031-CommandCamp-initial.png'
$level = Join-Path $project 'Docs\Validation\Typography\Level03.png'
$ranked = Join-Path $project 'Docs\Validation\MenuButtonAudit\043-RankedOverview-initial.png'
$presentationPath = Join-Path $output 'TowerDefense_Intro_8s.pptx'
$videoPath = Join-Path $output 'TowerDefense_Intro_8s.mp4'
$previewPath = Join-Path $output 'TowerDefense_Intro_Preview.png'

foreach ($path in @($menuBackground, $logo, $camp, $level, $ranked)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Missing asset: $path" }
}

function Rgb([int]$red, [int]$green, [int]$blue) {
    return $red + ($green -shl 8) + ($blue -shl 16)
}

function Add-Image($slide, [string]$path, [single]$left, [single]$top, [single]$width, [single]$height) {
    return $slide.Shapes.AddPicture($path, 0, -1, $left, $top, $width, $height)
}

function Add-Dim($slide, [single]$transparency) {
    $shape = $slide.Shapes.AddShape(1, 0, 0, 960, 540)
    $shape.Fill.ForeColor.RGB = Rgb 10 18 11
    $shape.Fill.Transparency = $transparency
    $shape.Line.Visible = 0
}

function Add-Caption($slide, [string]$title, [string]$subtitle) {
    $strip = $slide.Shapes.AddShape(1, 0, 388, 960, 152)
    $strip.Fill.ForeColor.RGB = Rgb 23 16 10
    $strip.Fill.Transparency = 0.19
    $strip.Line.Visible = 0

    $heading = $slide.Shapes.AddTextbox(1, 70, 404, 820, 61)
    $heading.TextFrame.TextRange.Text = $title
    $heading.TextFrame.TextRange.Font.Name = 'Arial'
    $heading.TextFrame.TextRange.Font.Size = 35
    $heading.TextFrame.TextRange.Font.Bold = -1
    $heading.TextFrame.TextRange.Font.Color.RGB = Rgb 255 207 82
    $heading.TextFrame.TextRange.ParagraphFormat.Alignment = 2
    $heading.TextFrame.MarginLeft = 0
    $heading.TextFrame.MarginRight = 0

    $sub = $slide.Shapes.AddTextbox(1, 70, 468, 820, 44)
    $sub.TextFrame.TextRange.Text = $subtitle
    $sub.TextFrame.TextRange.Font.Name = 'Arial'
    $sub.TextFrame.TextRange.Font.Size = 19
    $sub.TextFrame.TextRange.Font.Color.RGB = Rgb 255 241 209
    $sub.TextFrame.TextRange.ParagraphFormat.Alignment = 2
    $sub.TextFrame.MarginLeft = 0
    $sub.TextFrame.MarginRight = 0
}

function Set-Timing($slide, [single]$seconds) {
    $transition = $slide.SlideShowTransition
    $transition.AdvanceOnClick = 0
    $transition.AdvanceOnTime = -1
    $transition.AdvanceTime = $seconds
    $transition.EntryEffect = 1793 # Fade
    $transition.Duration = 0.35
}

$hadPowerPoint = @(Get-Process POWERPNT -ErrorAction SilentlyContinue).Count -gt 0
$app = $null
$presentation = $null
try {
    $app = New-Object -ComObject PowerPoint.Application
    $app.Visible = -1
    $presentation = $app.Presentations.Add(-1)
    $presentation.PageSetup.SlideWidth = 960
    $presentation.PageSetup.SlideHeight = 540

    $slide1 = $presentation.Slides.Add(1, 12)
    Add-Image $slide1 $menuBackground 0 0 960 540 | Out-Null
    Add-Dim $slide1 0.38
    Add-Image $slide1 $logo 160 125 640 282 | Out-Null
    Set-Timing $slide1 2.0

    $slide2 = $presentation.Slides.Add(2, 12)
    Add-Image $slide2 $camp 0 0 960 540 | Out-Null
    Add-Caption $slide2 'DOANH TRẠI CHỈ HUY' 'Chuẩn bị phòng tuyến trước khi tấn công'
    Set-Timing $slide2 2.0

    $slide3 = $presentation.Slides.Add(3, 12)
    Add-Image $slide3 $level 0 0 960 540 | Out-Null
    Add-Caption $slide3 'BẢO VỆ CĂN CỨ' 'Xây tháp · Chặn từng đợt quái'
    Set-Timing $slide3 2.0

    $slide4 = $presentation.Slides.Add(4, 12)
    Add-Image $slide4 $ranked 0 0 960 540 | Out-Null
    Add-Caption $slide4 'ĐẤU HẠNG 1V1' 'Thủ vững · Tấn công đúng lúc'
    Set-Timing $slide4 2.0

    $presentation.SlideShowSettings.AdvanceMode = 2
    $presentation.SaveAs($presentationPath, 24)
    $slide1.Export($previewPath, 'PNG', 1600, 900)
    $presentation.CreateVideo($videoPath, $true, 2, 1080, 30, 85)

    $deadline = (Get-Date).AddMinutes(5)
    $lastSize = -1L
    $stable = 0
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 3
        if (Test-Path -LiteralPath $videoPath) {
            $size = (Get-Item -LiteralPath $videoPath).Length
            if ($size -gt 100000 -and $size -eq $lastSize) { $stable++ } else { $stable = 0 }
            $lastSize = $size
            if ($stable -ge 3) { break }
        }
    }
    if (-not (Test-Path -LiteralPath $videoPath) -or (Get-Item -LiteralPath $videoPath).Length -lt 100000) {
        throw "PowerPoint did not finish exporting the MP4. Status: $($presentation.CreateVideoStatus)"
    }
    Write-Output "VIDEO=$videoPath"
    Write-Output "PRESENTATION=$presentationPath"
    Write-Output "PREVIEW=$previewPath"
    Write-Output "BYTES=$((Get-Item -LiteralPath $videoPath).Length)"
}
finally {
    if ($presentation -ne $null) { $presentation.Close() }
    if ($app -ne $null -and -not $hadPowerPoint) { $app.Quit() }
}
