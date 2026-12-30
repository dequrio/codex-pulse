# SPDX-License-Identifier: GPL-3.0-only
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$dest = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $PWD 'CodexPulse.streamDeckPlugin'),$dest)
$dir = Join-Path $dest 'com.dequrio.codexpulse.sdPlugin'
$source = "$dest-src"
Expand-Archive -LiteralPath CodexPulse-source.zip -DestinationPath $source
if (@(Get-ChildItem $dest -Force).Count -ne 1) { throw 'Unexpected installation root' }
if (Get-ChildItem $dir -Force -Directory) { throw 'Unexpected subdirectory in plugin' }
foreach ($f in Get-ChildItem $dir -Force -File) {
    if ($f.Name -notmatch '^(LICENSE|CodexPulse[.]exe|settings[.]html|(?:en|ru|manifest)[.]json|[\w@-]+[.]png)$') { throw "Unexpected plugin file $f" }
}
if (Get-ChildItem $source -Recurse -File -Include *.exe,*.dll,*.zip,*.tar,*.gz) { throw 'Unexpected source payload' }
foreach ($file in 'Pulse.cs','LICENSE','build.ps1','README.md','com.dequrio.codexpulse.sdPlugin/manifest.json') {
    if (!(Test-Path (Join-Path $source $file) -PathType Leaf)) { throw "Missing $file" }
}
foreach ($file in 'manifest.json','en.json','ru.json') {
    Get-Content (Join-Path $dir $file) -Raw -Encoding UTF8 | ConvertFrom-Json | Out-Null
}
$m = Get-Content (Join-Path $dir 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($m.Actions.Count -ne 4 -or @($m.Actions.UUID | Sort-Object -Unique).Count -ne 4) {
    throw 'Expected four distinct actions'
}
if ($m.CodePathWin -ne 'CodexPulse.exe') { throw 'Incorrect executable name' }
foreach ($file in 'LICENSE','settings.html','CodexPulse.exe') {
    if (!(Test-Path (Join-Path $dir $file) -PathType Leaf)) { throw "Missing $file" }
}
foreach ($a in $m.Actions) {
    if (!$a.UUID -or !(Test-Path (Join-Path $dir ($a.Icon + '.png')))) { throw 'Invalid action or missing icon' }
}
$assembly = [Reflection.Assembly]::LoadFile((Join-Path $dir 'CodexPulse.exe'))
$type = $assembly.GetType('Pulse',$true)
function Test-PulseResult($method, [object[]]$values, $expected) {
    $actual = $type.GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic').Invoke($null,$values)
    if ($actual -cne $expected) { throw "$method expected $expected, got $actual" }
}
Test-PulseResult ValidDay @('2024-02-29') $true
Test-PulseResult ValidDay @('2025-02-29') $false
Test-PulseResult ValidDay @('31.12.2026') $false
Test-PulseResult Compact @([long]999,$false) '999'
Test-PulseResult Compact @([long]1000,$false) '1K'
Test-PulseResult Compact @([long]1000000,$false) '1M'
Test-PulseResult Span @([long]59,$false) '59m'
Test-PulseResult Span @([long]300,$false) '5h'
Test-PulseResult Span @([long]10080,$false) '7d'
$draw = $type.GetMethod('Draw', [Reflection.BindingFlags]'Static,NonPublic')
$png = $draw.Invoke($null, @($false, $null))
$stream = New-Object IO.MemoryStream(,$png)
Add-Type -AssemblyName System.Drawing
$img = [Drawing.Image]::FromStream($stream)
if ($img.Width -ne 190 -or $img.Height -ne 190) { throw 'Expected 2x95 key image' }
$img.Dispose()
$stream.Dispose()
Write-Output 'Package, resources, four actions and nine functional checks passed.'
Get-FileHash CodexPulse.streamDeckPlugin -Algorithm SHA256
