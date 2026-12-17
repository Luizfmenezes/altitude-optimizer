# Compila o Altitude Optimizer em programa\bin\AltitudeOptimizer.exe.
# e o instalador em programa\bin\setup\AltitudeOptimizer-Setup.exe.
# Precisa do Visual Studio Build Tools e do .NET Framework 4.8 Developer Pack. Sem o pacote, use
# -Referencias com a pasta build do NuGet Microsoft.NETFramework.ReferenceAssemblies.net48.
# -Teste gera bin\teste, com /telas e /testar, que não vão para a versão final.
param([string]$Referencias = 'C:\AltBuild\refs\net48\build', [switch]$Teste)
$config = if ($Teste) { 'Teste' } else { 'Release' }
$ErrorActionPreference = 'Stop'
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -find 'MSBuild\**\Bin\amd64\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild não encontrado. Instale o Visual Studio Build Tools.' }

# O ícone já vem pronto no repositório. Com o kit da marca ao lado, ele é refeito.
$png = Join-Path $PSScriptRoot '..\altitude-dev-kit-da-marca_1\app\icone-vermelho.png'
if (Test-Path $png) {
$ico = Join-Path $PSScriptRoot 'Recursos\altitude.ico'
    Add-Type -AssemblyName System.Drawing
    $origem = [Drawing.Image]::FromFile((Resolve-Path $png))
$imagens = foreach ($t in 16, 20, 24, 32, 48, 64, 256) {
    $b = New-Object Drawing.Bitmap $t, $t
    $g = [Drawing.Graphics]::FromImage($b)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.SmoothingMode = 'AntiAlias'
    # Cantos arredondados, como os ícones do Windows 11.
    $r = [Math]::Max(2, [int]($t * 0.2)); $c = New-Object Drawing.Drawing2D.GraphicsPath
    $c.AddArc(0, 0, 2 * $r, 2 * $r, 180, 90); $c.AddArc($t - 2 * $r, 0, 2 * $r, 2 * $r, 270, 90)
    $c.AddArc($t - 2 * $r, $t - 2 * $r, 2 * $r, 2 * $r, 0, 90); $c.AddArc(0, $t - 2 * $r, 2 * $r, 2 * $r, 90, 90); $c.CloseFigure()
    $pincel = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#E3202B')); $g.FillPath($pincel, $c)
    $g.SetClip($c); $g.DrawImage($origem, 0, 0, $t, $t)
    $ms = New-Object IO.MemoryStream; $b.Save($ms, [Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $b.Dispose()
    , @($t, $ms.ToArray())
}
$origem.Dispose()
$s = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $s
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$imagens.Count); $pos = 6 + 16 * $imagens.Count
foreach ($i in $imagens) {
    $lado = [byte]($i[0] % 256)
    $w.Write($lado); $w.Write($lado); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$i[1].Length); $w.Write([uint32]$pos); $pos += $i[1].Length
}
foreach ($i in $imagens) { $w.Write([byte[]]$i[1]) }
[IO.File]::WriteAllBytes($ico, $s.ToArray())
}

[string[]]$ref = @(if (Test-Path $Referencias) { "/p:TargetFrameworkRootPath=$Referencias" })
function Compilar([string]$Projeto, [string]$Config) {
    & $msbuild (Join-Path $PSScriptRoot $Projeto) /nologo /v:minimal /t:Rebuild /p:Configuration=$Config /p:Platform=x64 @ref
    if ($LASTEXITCODE) { throw "A compilação de $Projeto falhou ($LASTEXITCODE)." }
}
Compilar 'AltitudeOptimizer.csproj' $config
if (-not $Teste) { Compilar 'Instalador\Instalador.csproj' 'Release' }
Get-ChildItem (Join-Path $PSScriptRoot 'bin') -Recurse -Filter *.exe | Select-Object FullName, Length
