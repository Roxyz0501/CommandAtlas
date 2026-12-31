$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'CommandAtlas/CommandAtlas.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
$build = Join-Path $PSScriptRoot 'CommandAtlas/bin/Release'
$artifacts = Join-Path $PSScriptRoot 'artifacts'
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
$sourceManifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CommandAtlas/CommandAtlas.json') -Encoding UTF8 -Raw | ConvertFrom-Json
$release = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'release-metadata.json') -Encoding UTF8 -Raw | ConvertFrom-Json
$built = Get-Content -LiteralPath (Join-Path $build 'CommandAtlas.json') -Encoding UTF8 -Raw | ConvertFrom-Json
foreach ($field in @('InternalName','AssemblyVersion','Punchline','Description','RepoUrl','IconUrl','DalamudApiLevel')) {
    $expected = [string]$sourceManifest.$field
    if ([string]::IsNullOrWhiteSpace($expected) -or
        ![string]::Equals($expected, [string]$built.$field, [StringComparison]::Ordinal) -or
        ![string]::Equals($expected, [string]$release.$field, [StringComparison]::Ordinal)) {
        throw "Manifest mismatch in $field"
    }
}
$target = Join-Path $artifacts "CommandAtlas-$($built.AssemblyVersion).zip"
Add-Type -AssemblyName System.IO.Compression
$stream = [System.IO.File]::Open($target, [System.IO.FileMode]::Create)
$zip = [System.IO.Compression.ZipArchive]::new($stream, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in @('CommandAtlas.dll','GTranslate.dll','CommandAtlas.deps.json','CommandAtlas.json','LICENSE','NOTICE','GTranslate-LICENSE.txt','images/icon.png')) {
        $source = Join-Path $build $name
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $source, $name, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $zip.Dispose(); $stream.Dispose() }
Get-FileHash -LiteralPath $target -Algorithm SHA256
