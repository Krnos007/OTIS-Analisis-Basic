$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path (Split-Path $root -Parent) 'Dist\win-x64'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET 10 SDK no está instalado. Instale el SDK y vuelva a ejecutar este script.'
}
$version = [version](dotnet --version)
if ($version.Major -lt 10) { throw "Se requiere .NET SDK 10 o superior. Detectado: $version" }
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$projects = @(
    @{ Path = 'OTIS.Cli\OTIS.Cli.csproj'; Exe = 'OTIS.Cli.exe' },
    @{ Path = 'OTIS.Desktop\OTIS.Desktop.csproj'; Exe = 'OTIS.Desktop.exe' }
)
foreach ($item in $projects) {
    $project = Join-Path $root $item.Path
    $name = [IO.Path]::GetFileNameWithoutExtension($item.Exe)
    $out = Join-Path $dist $name
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o $out
    if ($LASTEXITCODE -ne 0) { throw "Falló la publicación de $name." }
    $exe = Join-Path $out $item.Exe
    if (-not (Test-Path $exe)) { throw "No se encontró $exe después de publicar." }
    Write-Host "Ejecutable creado: $exe"
    Get-FileHash $exe -Algorithm SHA256
}
Write-Host 'Publicación terminada. Los ejecutables publicados son autónomos y no requieren Internet para analizar archivos.'
