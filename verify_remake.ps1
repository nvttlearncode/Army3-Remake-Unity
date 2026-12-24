$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$requiredFiles = @(
    "ProjectSettings\ProjectVersion.txt",
    "Packages\manifest.json",
    "Assets\ArmyRemake\Core\ArmyRemake.Core.asmdef",
    "Assets\ArmyRemake\Runtime\ArmyRemake.Runtime.asmdef",
    "Assets\ArmyRemake\Editor\PrototypeSceneInstaller.cs",
    "Assets\ArmyRemake\Editor\ProjectConfigurator.cs"
)

foreach ($relativePath in $requiredFiles) {
    $absolutePath = Join-Path $projectRoot $relativePath
    if (-not (Test-Path -LiteralPath $absolutePath)) {
        throw "Missing required project file: $relativePath"
    }
}

Push-Location $projectRoot
try {
    dotnet run --project .\Tools\CoreValidation\CoreValidation.csproj
    if ($LASTEXITCODE -ne 0) { throw "Core validation failed." }

    dotnet build .\Tools\RuntimeCompileCheck\RuntimeCompileCheck.csproj --nologo
    if ($LASTEXITCODE -ne 0) { throw "Runtime compile check failed." }
}
finally {
    Pop-Location
}

Write-Host "Army Reborn source verification: OK"
