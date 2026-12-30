# SPDX-License-Identifier: GPL-3.0-only
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$plugin = 'com.dequrio.codexpulse.sdPlugin'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$stage = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
$src = "$stage\source"
$bin = "$stage\install\$plugin"
New-Item -ItemType Directory -Path "$src/$plugin",$bin -Force | Out-Null
try {
    Copy-Item LICENSE,README.md,README.ru.md,CHANGELOG.md,Pulse.cs,build.ps1 $src
    Copy-Item screenshots,tests $src -Recurse
    Copy-Item "$plugin/*.png","$plugin/manifest.json","$plugin/settings.html","$plugin/ru.json","$plugin/en.json",LICENSE "$src/$plugin"
    Copy-Item "$src/$plugin/*" $bin
    & $compiler /nologo /target:winexe /r:System.Web.Extensions.dll "/out:$bin\CodexPulse.exe" "Pulse.cs"
    if ($LASTEXITCODE) { throw 'Compilation failed.' }
    if (Get-ChildItem $src -Recurse -File -Include *.exe,*.dll,*.zip,*.tar,*.gz) { throw 'Binary or archive in source' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    foreach ($pair in @(@('install','CodexPulse.streamDeckPlugin'),@('source','CodexPulse-source.zip'))) {
        [IO.Compression.ZipFile]::CreateFromDirectory("$stage/$($pair[0])","$stage/$($pair[1])")
        Copy-Item "$stage/$($pair[1])" $PSScriptRoot -Force
    }
    Get-FileHash CodexPulse.streamDeckPlugin,CodexPulse-source.zip -Algorithm SHA256 | ForEach-Object {
        $_.Hash.ToLowerInvariant() + '  ' + (Split-Path $_.Path -Leaf)
    } | Set-Content SHA256SUMS.txt -Encoding ASCII
} finally {
    if ((Split-Path $stage -Parent) -eq $env:TEMP.TrimEnd('\') -and (Split-Path $stage -Leaf) -match '^[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

