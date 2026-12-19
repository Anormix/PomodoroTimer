# Builds an unsigned .msix for Microsoft Store upload (the Store signs it).
# Get the three identity values from Partner Center: App management > Product identity.
param(
  [Parameter(Mandatory)][string]$IdentityName,         # e.g. StudioStanev.RipenTomato
  [Parameter(Mandatory)][string]$Publisher,            # e.g. CN=XXXXXXXX-XXXX-...
  [Parameter(Mandatory)][string]$PublisherDisplayName, # e.g. Studio Stanev
  [string]$Version = '1.0.0.0'                         # 4 parts, last must be 0 for the Store
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
dotnet publish "$root\PomodoroTimer.csproj" -p:PublishProfile=FolderProfile -c Release
if ($LASTEXITCODE) { throw 'publish failed' }

$stage = Join-Path $PSScriptRoot 'stage'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory "$stage\Assets" | Out-Null
Copy-Item "$root\bin\Release\net8.0-windows\publish\win-x64\PomodoroTimer.exe" $stage
python "$PSScriptRoot\make_logos.py" "$root\Assets\app.ico" "$stage\Assets"
if ($LASTEXITCODE) { throw 'logo generation failed (needs Python + Pillow)' }

([IO.File]::ReadAllText("$PSScriptRoot\AppxManifest.template.xml", [Text.Encoding]::UTF8)).
  Replace('__IDENTITY_NAME__', $IdentityName).Replace('__PUBLISHER__', $Publisher).
  Replace('__PUBLISHER_DISPLAY__', $PublisherDisplayName).Replace('__VERSION__', $Version) |
  Set-Content "$stage\AppxManifest.xml" -Encoding utf8

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter makeappx.exe |
  Where-Object FullName -like '*\x64\*' | Sort-Object FullName | Select-Object -Last 1
if (-not $makeappx) { throw 'makeappx.exe not found (install the Windows SDK)' }
New-Item -ItemType Directory "$PSScriptRoot\output" -Force | Out-Null
$out = "$PSScriptRoot\output\RipenTomato_$Version.msix"
& $makeappx.FullName pack /o /d $stage /p $out
if ($LASTEXITCODE) { throw 'makeappx failed' }
Write-Host "Built $out"
