# Packs the Unity Windows build (Builds/Windows) into one self-contained exe:
#   Builds/CertifiedHater-Portable.exe
# Run after "Certified Hater > Build Windows Player":
#   powershell -ExecutionPolicy Bypass -File Tools\SingleExe\build-single-exe.ps1
$ErrorActionPreference = 'Stop'
$here    = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Resolve-Path (Join-Path $here '..\..')
$build   = Join-Path $project 'Builds\Windows'
$out     = Join-Path $project 'Builds\CertifiedHater-Portable.exe'
$work    = Join-Path $env:TEMP ('ch-singleexe-' + [guid]::NewGuid().ToString('N'))
$csc     = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path (Join-Path $build 'CertifiedHater.exe'))) { throw "No build found at $build" }
if (-not (Test-Path $csc)) { throw "csc.exe not found at $csc" }

New-Item -ItemType Directory -Path $work | Out-Null
try {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem, System.Drawing

    # 1. Zip the player, leaving out Unity's "don't ship" debug-symbol folder.
    $zip = Join-Path $work 'payload.zip'
    $fs = [IO.File]::Open($zip, 'CreateNew')
    $archive = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create)
    $base = (Resolve-Path $build).Path.TrimEnd('\') + '\'
    Get-ChildItem $build -Recurse -File |
        Where-Object { $_.FullName -notmatch '_BackUpThisFolder_ButDontShipItWithYourGame' } |
        ForEach-Object {
            $name = $_.FullName.Substring($base.Length).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $name, 'Optimal')
        }
    $archive.Dispose(); $fs.Dispose()

    # 2. Version id = hash of the payload, so a new build unpacks to a fresh folder.
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.Substring(0, 16)
    Set-Content -Encoding UTF8 (Join-Path $work 'PayloadId.cs') `
        "static partial class Launcher { const string PayloadId = `"$hash`"; }"

    # 3. Reuse the game's icon.
    $ico = Join-Path $work 'game.ico'
    $icon = [Drawing.Icon]::ExtractAssociatedIcon((Join-Path $build 'CertifiedHater.exe'))
    $ifs = [IO.File]::Create($ico); $icon.Save($ifs); $ifs.Dispose()

    # 4. Compile the launcher with the payload embedded.
    & $csc /nologo /target:winexe /platform:anycpu /optimize+ `
        "/out:$out" "/win32icon:$ico" "/resource:$zip,payload.zip" `
        /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
        (Join-Path $here 'Launcher.cs') (Join-Path $work 'PayloadId.cs')
    if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }

    $mb = (Get-Item $out).Length / 1MB
    Write-Host ("Built {0} ({1:N1} MB, payload {2})" -f $out, $mb, $hash)
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
