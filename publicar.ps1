<#
.SYNOPSIS
  Compila CinetCore y lo publica como release de GitHub.
.EXAMPLE
  .\publicar.ps1 1.28.0 -SoloCompilar     # genera los archivos en bin\publicar, no sube nada
  .\publicar.ps1 1.28.0 -Prueba           # lo sube como pre-release: ninguna PC se actualiza sola
  .\publicar.ps1 1.28.0                   # lo publica para todas las PCs
.NOTES
  Para probar un pre-release en una PC, agregar en su dbconfig.ini:
    UrlActualizaciones=https://github.com/<repo>/releases/download/v1.28.0/version.json
  Para pasarlo a todas las PCs:
    gh release edit v1.28.0 --repo <repo> --prerelease=false --latest
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$Repo = 'SantiA21/cinetcore-releases',
    [switch]$Obligatoria,
    [switch]$Prueba,
    [switch]$SoloCompilar
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$utf8 = New-Object Text.UTF8Encoding($false)
$latin1 = [Text.Encoding]::GetEncoding(28591)   # ida y vuelta sin alterar bytes

if (-not $SoloCompilar -and -not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw 'Falta GitHub CLI. Instalar con: winget install GitHub.cli   y despues: gh auth login'
}

# 1. Novedades: la primera entrada del changelog tiene que ser la de esta version
$changelog = [IO.File]::ReadAllText("$PSScriptRoot\repo\changelog.txt", $utf8)
if ($changelog -notmatch '(?s)^\uFEFF?\s*\[([\d.]+)\]\s*(.*?)(?=\r?\n\s*\[\d|\z)' -or $Matches[1] -ne $Version) {
    throw "La primera entrada de repo\changelog.txt no es [$Version]. Agregar las novedades antes de publicar."
}
$novedades = $Matches[2].Trim()

if (git status --porcelain) { Write-Warning 'Hay cambios sin commitear: van a quedar incluidos en el .exe.' }

# 2. Version
$infoPath = "$PSScriptRoot\Properties\AssemblyInfo.cs"
$info = [IO.File]::ReadAllText($infoPath, $latin1)
$info = $info -replace '(Assembly(?:File)?Version\(")[\d.]+("\))', "`${1}$Version`${2}"
[IO.File]::WriteAllText($infoPath, $info, $latin1)

# 3. Compilar
$salida = "$PSScriptRoot\bin\publicar\$Version"
if (Test-Path $salida) { Remove-Item $salida -Recurse -Force }
dotnet publish CinetCore.csproj -c Release -r win-x64 --self-contained true -o $salida `
    /p:PublishSingleFile=true /p:EnableCompressionInSingleFile=true `
    /p:IncludeNativeLibrariesForSelfExtract=true /p:DebugType=none `
    /p:OptimizationPreference=Speed /p:TieredCompilation=true -v:q -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion.' }

$exe = "$salida\CinetCore.exe"
$compilada = (Get-Item $exe).VersionInfo.FileVersion
if ($compilada -ne $Version) { throw "El .exe quedo con la version $compilada en vez de $Version." }

# 4. Las contrasenas de dbconfig.ini no pueden viajar dentro del .exe (el release es publico)
if (Test-Path dbconfig.ini) {
    $dll = $latin1.GetString([IO.File]::ReadAllBytes("$PSScriptRoot\bin\Release\net8.0-windows7.0\win-x64\CinetCore.dll"))
    $dll = $dll.Replace([string][char]0, '')
    foreach ($linea in Get-Content dbconfig.ini) {
        if ($linea -notmatch '^\s*[;#]' -and $linea -match 'Password\s*=\s*([^;]+)' -and $dll.Contains($Matches[1].Trim())) {
            throw 'El .exe contiene una contrasena de dbconfig.ini. No se publica.'
        }
    }
}

# 5. Manifiesto
$manifiesto = [ordered]@{
    version     = $Version
    url         = "https://github.com/$Repo/releases/download/v$Version/CinetCore.exe"
    sha256      = (Get-FileHash $exe -Algorithm SHA256).Hash
    obligatoria = [bool]$Obligatoria
    novedades   = $novedades
}
[IO.File]::WriteAllText("$salida\version.json", ($manifiesto | ConvertTo-Json), $utf8)
[IO.File]::WriteAllText("$salida\novedades.txt", $novedades, $utf8)
Write-Host "Listo: $salida" -ForegroundColor Green
if ($SoloCompilar) { return }

# 6. Publicar
$destino = if ($Prueba) { 'PRE-RELEASE: ninguna PC se actualiza sola' } else { 'TODAS las PCs' }
if ((Read-Host "Publicar $Version en $Repo ($destino)? Escribir SI para confirmar") -cne 'SI') { 'Cancelado.'; return }

$ghArgs = @('release', 'create', "v$Version", $exe, "$salida\version.json", '--repo', $Repo, '--title', "CinetCore $Version", '--notes-file', "$salida\novedades.txt")
if ($Prueba) { $ghArgs += '--prerelease' } else { $ghArgs += '--latest' }
gh @ghArgs
if ($LASTEXITCODE -ne 0) { throw 'GitHub CLI no pudo crear el release.' }
Write-Host "Publicado. Falta commitear el cambio de version en el codigo." -ForegroundColor Green
