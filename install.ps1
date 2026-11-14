# More Pixel Filters: download, verify, then open the menu. No auto-flashing.
$ErrorActionPreference = 'Stop'
function Get-VerifiedHash([string]$Path) {
    $Stream = [IO.File]::OpenRead($Path)
    $Hasher = [Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($Hasher.ComputeHash($Stream)).Replace('-','').ToLowerInvariant() }
    finally { $Hasher.Dispose(); $Stream.Dispose() }
}
$Repository = 'Demon0H/charmera-more-pixel-filters'
$ExpectedHash = 'e3a9e6e8d91f9d63b1273903d9ea3c6773cda2c68a8e7df7732cc9cbf6917038'
if ($Repository -eq 'OWNER/REPO') { throw 'This package has not been published: configure the GitHub repository first.' }
$Uri = 'https://raw.githubusercontent.com/' + $Repository + '/main/dist/2026.11.14.2/more-pixel-filters.ps1'
$Cache = Join-Path $env:LOCALAPPDATA ('MorePixelFilters\downloads\' + $ExpectedHash)
[IO.Directory]::CreateDirectory($Cache) | Out-Null
$Target = Join-Path $Cache 'more-pixel-filters.ps1'
if (Test-Path -LiteralPath $Target) {
    if ((Get-VerifiedHash $Target) -ne $ExpectedHash) {
        throw 'Cached script hash mismatch. No script was executed.'
    }
} else {
    $Temporary = Join-Path $Cache ([Guid]::NewGuid().ToString('N') + '.download')
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $Uri -OutFile $Temporary
        if ((Get-VerifiedHash $Temporary) -ne $ExpectedHash) {
            throw 'Downloaded script hash mismatch. No script was executed.'
        }
        [IO.File]::Move($Temporary,$Target)
    } finally {
        if (Test-Path -LiteralPath $Temporary) { Remove-Item -LiteralPath $Temporary }
    }
}
$Engine = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
& $Engine -NoLogo -NoProfile -ExecutionPolicy Bypass -File $Target
if ($LASTEXITCODE -ne 0) { throw ('Menu exited with code ' + $LASTEXITCODE) }
