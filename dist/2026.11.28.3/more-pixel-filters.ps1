# More Pixel Filters batch selector for Windows PowerShell 5.1.
param([ValidateSet('auto','zh-CN','en')][string]$Language = 'auto', [switch]$VerifyOnly, [ValidateSet('v006','v012')][string]$VerifyBatch = 'v012')
$ErrorActionPreference = 'Stop'
$Zh = $Language -eq 'zh-CN' -or ($Language -eq 'auto' -and (Get-UICulture).Name -like 'zh*')
function T($Chinese,$English) { if ($Zh) { $Chinese } else { $English } }

$BaseUrl = 'https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/'
$Images = @{
    'v006' = @{
        Name = 'JH_5408202611130001_0F14583C.bin'
        Hash = '23704722a192371387c69ce5317ab6c28177316e129b317d88db7b3438a95053'
        Timestamp = '202611130001'
        TimestampOffset = 0x218c4
    }
    'v012' = @{
        Name = 'JH_5408202611280001_0FC56E6B.bin'
        Hash = '9c3b2d389ec1968cae8a53c19f34be2d033b73114476443af90d1aabdeb8469f'
        Timestamp = '202611280001'
        TimestampOffset = 0x218d0
    }
}
function Assert-Hash([string]$Path,[string]$Expected) {
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ine $Expected) {
        throw (T '文件 SHA256 校验失败。' 'File SHA256 mismatch.')
    }
}

function Get-BundleFile([string]$RelativePath,[string]$Expected) {
    $local = Join-Path $PSScriptRoot ([IO.Path]::GetFileName($RelativePath))
    if (Test-Path -LiteralPath $local -PathType Leaf) {
        Assert-Hash $local $Expected
        return $local
    }
    $cache = Join-Path $env:LOCALAPPDATA ('MorePixelFilters\downloads\' + $Expected)
    [IO.Directory]::CreateDirectory($cache) | Out-Null
    $target = Join-Path $cache ([IO.Path]::GetFileName($RelativePath))
    if (-not (Test-Path -LiteralPath $target -PathType Leaf)) {
        $tmp = Join-Path $cache ([Guid]::NewGuid().ToString('N') + '.download')
        try {
            [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -UseBasicParsing -Uri ($BaseUrl + $RelativePath) -OutFile $tmp
            Assert-Hash $tmp $Expected
            [IO.File]::Move($tmp,$target)
        } finally {
            if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) }
        }
    }
    Assert-Hash $target $Expected
    return $target
}

function Get-FirmwareImage([hashtable]$Image) {
    $path = Get-BundleFile ('firmware/modified/' + $Image.Name) $Image.Hash
    $bytes = [IO.File]::ReadAllBytes($path)
    if ($bytes.Length -ne 1966080 -or
        [Text.Encoding]::ASCII.GetString($bytes,0,4) -cne 'SPII' -or
        [Text.Encoding]::ASCII.GetString($bytes,$Image.TimestampOffset,12) -cne $Image.Timestamp) {
        throw (T '固件格式或时间戳不匹配。' 'Firmware format or timestamp mismatch.')
    }
    $sum = 0L
    foreach ($byte in $bytes) { $sum += $byte }
    if (('JH_5408{0}_{1:X8}.bin' -f $Image.Timestamp,$sum) -cne $Image.Name) {
        throw (T '固件文件名校验和不匹配。' 'Firmware filename checksum mismatch.')
    }
    return $path
}

if ($VerifyOnly) {
    Get-FirmwareImage $Images[$VerifyBatch]
    return
}

function Stage-Firmware([string]$Batch) {
    $image = $Images[$Batch]
    if ($Batch -eq 'v012') {
        Write-Host (T 'v012 固件仅适用于已确认是 v012 / OV9732 的新批次 1987 或二代千禧。' 'The v012 firmware is for confirmed OV9732 units: later-batch KODAK CHARMERA 1987 and Millennium II.')
        Write-Host (T '如果你的相机是二代千禧，刷入后会使用一代 CHARMERA 原生滤镜库，并加入本项目的新滤镜。本项目不提供刷回二代千禧原厂固件的方法。' 'Millennium II: This update replaces the filter library with the first-generation CHARMERA stock filters and adds this project''s filters. This project does not provide a way to flash back to Millennium II stock firmware.')
    } else {
        Write-Host (T 'v006 固件仅适用于 v006 / SP140A 的早期 1987。' 'The v006 firmware is for early-batch KODAK CHARMERA 1987 with SP140A.')
    }
    Write-Host (T '工具无法通过 USB 自动识别传感器。直接安装不会读取或备份设备固件。' 'USB does not identify the sensor. Direct installation does not read or back up the camera firmware.')
    if ((Read-Host ((T '已确认相机批次时请输入 ' 'Confirm your camera batch by typing ') + $Batch)) -cne $Batch) { return }

    $letter = Read-Host (T '输入相机 microSD 的盘符，例如 E:' 'Enter the camera microSD drive letter, e.g. E:')
    if ($letter -notmatch '^[D-Zd-z]:?$') { throw (T '无效盘符。' 'Invalid drive letter.') }
    $root = $letter.Substring(0,1).ToUpperInvariant() + ':\'
    $drive = [IO.DriveInfo]::new($root)
    if (!$drive.IsReady -or $drive.DriveType -ne [IO.DriveType]::Removable) {
        throw (T '所选盘符不是可用的可移动磁盘。' 'The selected drive is not a ready removable disk.')
    }
    if (Get-ChildItem -LiteralPath $root -Filter 'JH_5408*.bin' -File -Force) {
        throw (T '卡上已有升级文件，请先移除，再运行安装。' 'An upgrade file is already on the card. Remove it before retrying.')
    }
    $path = Get-FirmwareImage $image
    Write-Host ((T '目标盘符 ' 'Target drive ') + $root + '  ' + $image.Name)
    Write-Host (T '刷写可能导致相机变砖或数据丢失，后果由你自行承担，本项目及作者不负责。' 'Flashing may brick the camera or cause data loss. You assume the risk.')
    if ((Read-Host (T '输入小写 yes 写入升级文件，其他输入取消' 'Type lowercase yes to stage the update, or press Enter to cancel')) -cne 'yes') { return }
    if (Get-ChildItem -LiteralPath $root -Filter 'JH_5408*.bin' -File -Force) {
        throw (T '卡上出现了升级文件，已停止。' 'An upgrade file appeared on the card. Stopped.')
    }
    $temporary = Join-Path $root ([Guid]::NewGuid().ToString('N') + '.download')
    $target = Join-Path $root $image.Name
    try {
        [IO.File]::Copy($path,$temporary,$false)
        Assert-Hash $temporary $image.Hash
        [IO.File]::Move($temporary,$target)
    } finally {
        if ([IO.File]::Exists($temporary)) { [IO.File]::Delete($temporary) }
    }
    Write-Host (T '升级文件已写卡并校验。安全弹出，关机插卡后开机，等升级到 100%。升级完成后关机取卡，用读卡器删除这份升级文件。' 'SD update file staged and verified. Safely eject, insert the card with the camera off, and power on. Wait for 100%, then power off and remove the update file using a card reader.')
}

Write-Host (T '更多像素滤镜 · 直接安装' 'More Pixel Filters | Direct installation')
Write-Host (T '1 v006 / SP140A：KODAK CHARMERA 1987 早期批次' '1 v006 / SP140A: Early-batch KODAK CHARMERA 1987')
Write-Host (T '2 v012 / OV9732：KODAK CHARMERA 1987 新批次、二代千禧' '2 v012 / OV9732: Later-batch KODAK CHARMERA 1987 and Millennium II')
Write-Host (T '0 退出（不确定批次请选择退出）' '0 Exit (choose this if unsure of the batch)')
Write-Host (T '如果菜单正常但无法进入拍摄界面，请先核对传感器，再选对应的固件。' 'If the menu opens but shooting mode hangs, verify the sensor before choosing the matching firmware.')
Write-Host (T '两版均不提供恢复。如需还原，请自行下载与相机硬件批次匹配的原版固件，本项目不提供原版固件、恢复工具或刷回教程。' 'To restore either version, obtain the matching original factory firmware yourself. This project does not provide factory firmware, a restore tool, or flashback instructions.')
switch (Read-Host (T '选择 [0–2]' 'Select [0–2]')) {
    '1' { Stage-Firmware 'v006' }
    '2' { Stage-Firmware 'v012' }
}
