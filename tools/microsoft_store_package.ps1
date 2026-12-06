param([Parameter(Mandatory=$true)][string]$GameDir,
      [Parameter(Mandatory=$true)][string]$OutputDir)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path $GameDir).Path
if (-not (Test-Path (Join-Path $root 'MicrosoftGame.config'))) { throw 'Missing manifest' }
New-Item -ItemType Directory -Force $OutputDir | Out-Null
$output = (Resolve-Path $OutputDir).Path
if ($root -eq $output -or $output.StartsWith($root + '\\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Output must be outside game directory' }
# October 2026 public GDK, pinned to the Microsoft WinGet manifest and verified before execution.
$url = 'https://download.microsoft.com/download/6a0182a2-1b1a-4b2a-816b-27451119e490/GDK_2610.0.9661.zip'
$expected = 'B5773C5FDF0B5B1AF0C35F9B7D22CF27D58C6F3FAFD4F61E0E01477E0194480B'
$tmp = Join-Path $env:RUNNER_TEMP 'evergrove-gdk-2610'
New-Item -ItemType Directory -Force $tmp | Out-Null
$zip = Join-Path $tmp 'gdk.zip'
Invoke-WebRequest -Uri $url -OutFile $zip
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $expected) { throw 'Microsoft GDK checksum mismatch' }
$extract = Join-Path $tmp 'setup'
Expand-Archive $zip -DestinationPath $extract -Force
$setup = Get-ChildItem $extract -Recurse -File -Filter PGDK.exe | Select-Object -First 1
if (-not $setup) { throw 'PGDK.exe missing from installer' }
$process = Start-Process -FilePath $setup.FullName -WorkingDirectory $setup.DirectoryName -ArgumentList '/q' -Wait -PassThru
if ($process.ExitCode -notin @(0,3010)) { throw "GDK installation failed: $($process.ExitCode)" }
$roots = @("${env:ProgramFiles(x86)}\Microsoft GDK", "$env:ProgramFiles\Microsoft GDK")
$makepkg = @(foreach ($dir in $roots) { if (Test-Path $dir) { Get-ChildItem $dir -Recurse -File -Filter makepkg.exe -ErrorAction SilentlyContinue } }) |
    Sort-Object @{Expression={$_.VersionInfo.FileVersionRaw};Descending=$true} | Select-Object -First 1
if (-not $makepkg) { throw 'Installed GDK makepkg.exe not found' }
Write-Host "Using $($makepkg.FullName)"
# Strip Unity development-only symbols and crash/debug back-up folders.
Get-ChildItem $root -Recurse -File -Filter '*.pdb' | Remove-Item -Force
Get-ChildItem $root -Directory | Where-Object { $_.Name -like '*_BackUpThisFolder_ButDontShipItWithYourGame' -or $_.Name -like '*_BurstDebugInformation_DoNotShip' } | Remove-Item -Recurse -Force
& $makepkg.FullName pack /msixvc2 /d $root /pc /pd $output
if ($LASTEXITCODE -ne 0) { throw "MakePkg failed: $LASTEXITCODE" }
$packages = @(Get-ChildItem $output -File -Filter '*.msixvc')
if ($packages.Count -ne 1 -or $packages[0].Length -le 0) { throw 'Expected one nonempty MSIXVC package' }
$packages | ForEach-Object { "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash)  $($_.Name)" } | Set-Content (Join-Path $output 'SHA256SUMS.txt')
Write-Host "Package generated: $($packages[0].Name). Review validator output and test on Windows before submission."
