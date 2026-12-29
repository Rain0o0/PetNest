[CmdletBinding()]
param(
    [string]$Output,
    [switch]$Test,
    [switch]$Compact
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$OutputEncoding = [Console]::OutputEncoding
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root '0.34-潮历'
$lab = Join-Path $root '.folio-build'
$build = Join-Path $lab 'bin'
$tag = [Guid]::NewGuid().ToString('N').Substring(0, 10)
if (-not $Output) { $Output = Join-Path $lab "try-$tag" }
$dest = [IO.Path]::GetFullPath($Output)
if (Test-Path -LiteralPath $dest) { throw "请提供一个不存在的新目录：$dest" }
if ((Get-FileHash -LiteralPath (Join-Path $source 'PetNest.dll')).Hash -ne '27AE11D13ADD89974BB0BD2BD74A2FDED96E553FED743766F1642410D1BF4616') {
    throw '需要原封不动的 0.34-潮历 发行目录。'
}
function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet 返回 $LASTEXITCODE" }
}
function Get-Binary([string]$Name) {
    return Join-Path $build "$Name/Release/net10.0-windows/$Name.dll"
}
if (-not (Test-Path -LiteralPath $lab)) { New-Item -Path $lab -ItemType Directory | Out-Null }
Invoke-Dotnet publish (Join-Path $PSScriptRoot 'FramePress/FramePress.csproj') -c Release -o (Join-Path $lab 'frame') "/p:ArtifactsPath=$lab/press-build" --nologo --verbosity quiet /p:UseSharedCompilation=false /p:EnableSourceControlManagerQueries=false /p:EnableSourceLink=false /p:IncludeSourceRevisionInInformationalVersion=false
foreach ($project in 'Link', 'Panel') {
    Invoke-Dotnet build (Join-Path $PSScriptRoot $project) -c Release --nologo --verbosity quiet
}
$module = Get-Binary 'PetNest.Harbor'
$check = Get-Binary 'Harbor.Check'
Invoke-Dotnet (Get-Binary 'Harbor.Link') $source $dest $module $PSScriptRoot
Invoke-Dotnet build (Join-Path $PSScriptRoot 'Check') -c Release --nologo --verbosity quiet "/p:UnderTest=$dest/PetNest.dll"
$manifest = Get-Content -LiteralPath (Join-Path $dest 'distribution.json') -Encoding utf8 -Raw | ConvertFrom-Json
foreach ($entry in $manifest.Files) {
    $item = Get-Item -LiteralPath (Join-Path $dest $entry.Name)
    if ($entry.Bytes -ne $item.Length -or $entry.Sha256 -ne (Get-FileHash -LiteralPath $item.FullName).Hash) {
        throw "清单校验失败：$($entry.Name)"
    }
}
$entry = Join-Path $dest 'PetNest.exe'
if ((Get-Item -LiteralPath $entry).VersionInfo.ProductVersion -ne $manifest.Version) { throw '程序版本号与发行清单不一致。' }
& $entry --dev-check | Write-Output
if ($LASTEXITCODE) { throw "原生入口检查失败：$LASTEXITCODE" }
if ($Test -or -not $Compact) {
    foreach ($name in 'PetNest.dll', 'PetNest.Harbor.dll', 'PetNest.Tides.dll', 'Application.dll', 'Domain.dll', 'Contracts.dll', 'Infrastructure.dll') {
        Copy-Item -LiteralPath (Join-Path $dest $name) -Destination (Split-Path $check)
    }
}
if (-not $Compact) {
    Invoke-Dotnet $check 'bake-companions' $dest
}
if ($Test) {
    $testFolder = Join-Path $lab "test-$tag"
    Invoke-Dotnet $check 'edition' $dest
    foreach ($mode in 'input-compare','input-check','input-dark','resource-compare','resource-check','resource-profile','resource-assets','resource-dark','library','bridge-forms','bridge-routes','bridge-dark','guide-compare', 'tide-compare', 'compare', 'logic', 'play', 'learn', 'room', 'life', 'paths', 'layout', 'persistence',
                       'economy', 'voyages', 'surfaces', 'seminars', 'dock', 'timed', 'tide-profile',
                       'manual', 'manual-inverse', 'guidance', 'delivery', 'orders', 'challenges', 'exams', 'shifts', 'materials', 'scenic',
                       'local', 'agenda', 'bank', 'market', 'isle-survey', 'isle-agenda', 'isle-shelf') {
        Invoke-Dotnet $check $mode (Join-Path $testFolder $mode)
    }
    Write-Host "离屏截图与测试数据：$testFolder"
}
Write-Host "可运行副本：$dest"
