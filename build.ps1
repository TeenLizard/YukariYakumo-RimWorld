$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root '1.6\Source\YukariYakumo\YukariYakumo.csproj'

# Locate the game's Managed folder automatically when possible.
if (-not $env:RIMWORLD_MANAGED) {
    $candidates = @(
        'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed',
        'C:\Program Files\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed',
        "${env:ProgramFiles(x86)}\Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed"
    ) | Where-Object { $_ } | Select-Object -Unique
    $found = $candidates | Where-Object { Test-Path (Join-Path $_ 'Assembly-CSharp.dll') } | Select-Object -First 1
    if ($found) { $env:RIMWORLD_MANAGED = $found }
}

# The project only directly references these game assemblies.
$required = @(
    'Assembly-CSharp.dll',
    'UnityEngine.CoreModule.dll',
    'UnityEngine.IMGUIModule.dll',
    'UnityEngine.TextRenderingModule.dll'
)

while (-not $env:RIMWORLD_MANAGED -or
       @($required | Where-Object { -not (Test-Path (Join-Path $env:RIMWORLD_MANAGED $_)) }).Count -gt 0) {
    $env:RIMWORLD_MANAGED = Read-Host 'Укажи полный путь к папке RimWorldWin64_Data\Managed'
    if (-not $env:RIMWORLD_MANAGED) { throw 'Путь к папке Managed не указан.' }
    $missing = @($required | Where-Object { -not (Test-Path (Join-Path $env:RIMWORLD_MANAGED $_)) })
    if ($missing.Count -gt 0) {
        Write-Host "В указанной папке не найдены: $($missing -join ', ')" -ForegroundColor Yellow
    }
}

$dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
if (-not $dotnet) { $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue }
if (-not $dotnet) { throw 'Команда dotnet не найдена. Установи .NET SDK.' }

Write-Host "RimWorld Managed: $env:RIMWORLD_MANAGED"
Write-Host "SDK: $(& $dotnet.Source --version)"
Write-Host 'Запускаю сборку через dotnet build...'
& $dotnet.Source build $project --configuration Release --verbosity minimal
if ($LASTEXITCODE -ne 0) { throw "Сборка завершилась с кодом $LASTEXITCODE" }

$assembly = Join-Path $root '1.6\Assemblies\YukariYakumo.dll'
if (-not (Test-Path $assembly)) { throw "Сборка завершилась, но DLL не найдена: $assembly" }
Write-Host "ГОТОВО: $assembly" -ForegroundColor Green
