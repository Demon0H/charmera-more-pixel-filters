# More Pixel Filters: download, verify, then open the menu. No auto-flashing.
$ErrorActionPreference = 'Stop'
function Get-VerifiedHash([string]$Path) {
    $Stream = [IO.File]::OpenRead($Path)
    $Hasher = [Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($Hasher.ComputeHash($Stream)).Replace('-','').ToLowerInvariant() }
    finally { $Hasher.Dispose(); $Stream.Dispose() }
}
$Repository = 'Demon0H/charmera-more-pixel-filters'
$ExpectedHash = '917e799a41712eff1dc819c2a6d46a240221b5e19f02e34e5e4d3e4a3b69f67c'
if ($Repository -eq 'OWNER/REPO') { throw 'This package has not been published: configure the GitHub repository first.' }
$Uri = 'https://raw.githubusercontent.com/' + $Repository + '/main/dist/2026.11.13.1/more-pixel-filters.cmd'
$Cache = Join-Path $env:LOCALAPPDATA ('MorePixelFilters\downloads\' + $ExpectedHash)
[IO.Directory]::CreateDirectory($Cache) | Out-Null
$Target = Join-Path $Cache 'more-pixel-filters.cmd'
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
Push-Location -LiteralPath $Cache
try { & $env:ComSpec /d /v:off /c more-pixel-filters.cmd }
finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { throw ('Menu exited with code ' + $LASTEXITCODE) }
