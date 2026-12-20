# SPDX-License-Identifier: GPL-3.0-only
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$plugin = 'com.dequrio.codexpulse.sdPlugin'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:winexe /r:System.Web.Extensions.dll "/out:$plugin\CodexPulse.exe" Pulse.cs
if ($LASTEXITCODE) { throw 'Compilation failed.' }
$stage = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path "$stage/source/$plugin" -Force | Out-Null
Copy-Item LICENSE,README.md,README.ru.md,CHANGELOG.md,Pulse.cs,build.ps1 "$stage/source"
Copy-Item screenshots "$stage/source" -Recurse
Copy-Item "$plugin/*.png","$plugin/manifest.json","$plugin/settings.html","$plugin/ru.json","$plugin/en.json" "$stage/source/$plugin"
Copy-Item LICENSE "$plugin/LICENSE"
Compress-Archive -Path $plugin,"$stage/source" -DestinationPath CodexPulse.zip -Force


