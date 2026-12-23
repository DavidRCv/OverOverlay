# Run from PowerShell on Windows. Each build gets an empty staging folder.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$stage = Join-Path $artifacts ([Guid]::NewGuid().ToString('N'))
$publish = Join-Path $stage 'OverOverlay'
$zip = Join-Path $artifacts 'OverOverlay-win-x64.zip'
New-Item -ItemType Directory -Path $publish -Force | Out-Null
dotnet publish (Join-Path $root 'src/OverOverlay') -c Release -r win-x64 --self-contained true `
    -o $publish -p:DebugType=None -p:DebugSymbols=false -p:IncludeSourceRevisionInInformationalVersion=false
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
foreach ($name in 'OverOverlay.exe','coreclr.dll','hostfxr.dll','PresentationFramework.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $publish $name))) { throw "Missing $name" }
}
if (Get-ChildItem $publish -Recurse -File -Include *.pdb,*.png,*.kra,options.json,selection.json) {
    throw 'Unexpected file in publish directory.'
}
$archive = Join-Path $stage 'OverOverlay-win-x64.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($publish, $archive, [IO.Compression.CompressionLevel]::Optimal, $true)
Copy-Item -LiteralPath $archive -Destination $zip -Force
Get-FileHash -LiteralPath $zip -Algorithm SHA256
