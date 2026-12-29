param(
    [string]$Target = (Join-Path $PSScriptRoot "QuotaDragon.exe"),
    [switch]$Smoke
)
$ErrorActionPreference = "Stop"
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
if (!(Test-Path -LiteralPath $compiler)) { throw "Windows .NET Framework 4.8 required." }
$Target = [System.IO.Path]::GetFullPath($Target)
Push-Location -LiteralPath $PSScriptRoot
try {
    $build = Join-Path $PSScriptRoot '.build'
    New-Item -ItemType Directory -Force -Path $build | Out-Null
    $refs = '/nologo','/codepage:65001','/optimize+','/r:System.Xaml.dll',
        "/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll"
    & $compiler @refs "/out:$build\Art.exe" Jade.cs Skin.cs Render.cs
    if ($LASTEXITCODE -ne 0) { throw "Could not compile the icon renderer" }
    & "$build\Art.exe" "$build\Icon.png"
    if ($LASTEXITCODE -ne 0) { throw "Icon generation failed" }
    Add-Type -AssemblyName System.Drawing
    $file = [System.IO.File]::Open((Join-Path $build 'dragon.ico'), [System.IO.FileMode]::Create)
    $writer = [System.IO.BinaryWriter]::new($file)
    $source = [System.Drawing.Image]::FromFile((Join-Path $build 'Icon.png'))
    try {
        $sizes = 16,24,32,48,64,128,256
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]$sizes.Count)
        $offset = 6 + 16*$sizes.Count
        $icons = @()
        foreach ($size in $sizes) {
            $image = [System.Drawing.Bitmap]::new($size,$size)
            $g = [System.Drawing.Graphics]::FromImage($image)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.DrawImage($source,[System.Drawing.Rectangle]::new(0,0,$size,$size))
            $stream = [System.IO.MemoryStream]::new()
            $image.Save($stream,[System.Drawing.Imaging.ImageFormat]::Png)
            $bytes = $stream.ToArray()
            $icons += ,$bytes
            $g.Dispose()
            $image.Dispose()
            $stream.Dispose()
            $writer.Write([byte]($size%256))
            $writer.Write([byte]($size%256))
            $writer.Write([uint16]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$bytes.Length)
            $writer.Write([uint32]$offset)
            $offset += $bytes.Length
        }
        foreach ($bytes in $icons) { $writer.Write([byte[]]$bytes) }
    } finally { $source.Dispose(); $writer.Dispose(); $file.Dispose() }
    $params = @('/nologo','/target:winexe','/platform:x64','/codepage:65001','/optimize+',
        "/win32icon:$build\dragon.ico", '/r:System.Web.Extensions.dll',
        '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Xaml.dll',
        "/r:$wpf\WindowsBase.dll", "/r:$wpf\PresentationCore.dll", "/r:$wpf\PresentationFramework.dll",
        "/out:$Target")
    if ($Smoke) { $params += '/define:QA' }
    & $compiler @params Feed.cs Bubble.cs Pet.cs Smoke.cs Jade.cs Skin.cs
    if ($LASTEXITCODE -ne 0) { throw "Compile failed" }
    Write-Output $Target
} finally { Pop-Location }
