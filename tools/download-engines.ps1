# HamedVPNs - engine updater / core strengthener
# Downloads the LATEST stable engines and places them where HamedVPNs expects them.
# Run this on Windows BEFORE packaging your release zip:
#   powershell -ExecutionPolicy Bypass -File tools\download-engines.ps1
#
# Engine layout expected by HamedVPNs:
#   Data\Xray\xray.exe            (Xray-core, proxy + load-balancing)
#   Data\sing_box\sing-box.exe    (sing-box, TUN / VPN mode)
#   Data\awg\amnezia-box.exe      (AmneziaWG engine)
#   Data\ipsec\hamedvpnsipsec.exe (IKEv2 engine - NOT downloadable, see step 4)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$data = Join-Path $root "Data"
New-Item -ItemType Directory -Force -Path "$data\Xray", "$data\sing_box", "$data\awg", "$data\ipsec" | Out-Null

function Get-LatestAsset([string]$repo, [string]$pattern) {
    $rel = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases/latest" `
        -Headers @{ "User-Agent" = "hamedvpns" }
    $asset = $rel.assets | Where-Object { $_.name -match $pattern } | Select-Object -First 1
    if (-not $asset) { throw "No asset matching '$pattern' found in $repo $($rel.tag_name)" }
    Write-Host ">> $repo $($rel.tag_name) -> $($asset.name)"
    return $asset.browser_download_url
}

function Fetch-And-Extract([string]$url, [string]$destDir, [string]$wanted) {
    $tmp = Join-Path $env:TEMP ([IO.Path]::GetFileName($url))
    Invoke-WebRequest -Uri $url -OutFile $tmp -UserAgent "hamedvpns"
    $tmpDir = Join-Path $env:TEMP ("hvns_" + [IO.Path]::GetRandomFileName())
    [IO.Compression.ZipFile]::ExtractToDirectory($tmp, $tmpDir)
    $exe = Get-ChildItem $tmpDir -Recurse -Filter $wanted | Select-Object -First 1
    if (-not $exe) { throw "$wanted not found inside $url" }
    Copy-Item $exe.FullName (Join-Path $destDir $wanted) -Force
    Remove-Item $tmp, $tmpDir -Recurse -Force
    Write-Host "   installed -> $destDir\$wanted"
}

Write-Host "=== 1) Xray-core (latest stable) ==="
$u = Get-LatestAsset "XTLS/Xray-core" "^Xray-windows-64\.zip$"
Fetch-And-Extract $u "$data\Xray" "xray.exe"

Write-Host "=== 2) sing-box (latest stable) ==="
$u = Get-LatestAsset "SagerNet/sing-box" "windows-amd64\.zip$"
Fetch-And-Extract $u "$data\sing_box" "sing-box.exe"

Write-Host "=== 3) AmneziaWG engine (amnezia-box) ==="
try {
    $u = Get-LatestAsset "amnezia-vpn/amnezia-box" "windows-amd64"
    Fetch-And-Extract $u "$data\awg" "amnezia-box.exe"
} catch {
    Write-Warning "amnezia-box step failed: $_"
    Write-Warning "Get it manually from https://github.com/amnezia-vpn/amnezia-box/releases and save as Data\awg\amnezia-box.exe"
}

Write-Host "=== 4) IKEv2 engine (hamedvpnsipsec.exe) - MANUAL STEP ==="
Write-Host "This engine has no public repository. Copy crimsonipsec.exe from a"
Write-Host "CrimsonX v3.3.3 release zip into Data\ipsec\ and rename it to hamedvpnsipsec.exe:"
Write-Host "  Copy-Item <extracted>\Data\ipsec\crimsonipsec.exe $data\ipsec\hamedvpnsipsec.exe"

Write-Host ""
Write-Host "Done. Bundle the Data folder into your release zip alongside the app exe."
Write-Host "Check engine versions inside the app: Settings shows Xray / sing-box versions."
