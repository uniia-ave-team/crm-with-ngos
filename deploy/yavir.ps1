<#
Manages Yavir CRM on this Windows computer with Docker Desktop. The .cmd files next to it run it:
start.cmd, stop.cmd, backup.cmd, update.cmd, restore.cmd. From a terminal:
  powershell -NoProfile -ExecutionPolicy Bypass -File yavir.ps1 <command> [argument]
Commands: start, stop, status, backup, backups, restore [name|latest], update [version], logs [service].
Documentation: https://uniia-ave-team.github.io/yavir/deployment/laptop/
This file is UTF-8 with a byte order mark: Windows PowerShell 5.1 reads Ukrainian text only then.
#>
param(
    [Parameter(Position = 0)] [string] $Command = 'start',
    [Parameter(Position = 1)] [string] $Argument = '',
    # restore without the question; for scripts.
    [switch] $Yes
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Continue'
Set-Location -LiteralPath $PSScriptRoot

$Repo = 'uniia-ave-team/yavir'
$Docs = 'https://uniia-ave-team.github.io/yavir/deployment/laptop/'
$WebUrl = 'http://localhost:8080'
# .env sets COMPOSE_PATH_SEPARATOR=":", the same as on Linux and macOS.
$ComposeFiles = 'compose.yaml:compose.laptop.yaml'
$BackupName = '^\d{4}-\d{2}-\d{2}_\d{6}$'
# Files of the kit that an update replaces; .env and backups stay as they are.
$KitFiles = @('compose.yaml', 'compose.server.yaml', 'compose.laptop.yaml', 'Caddyfile', 'backup.sh',
    '.env.example', 'README.md', 'VERSION', 'LICENSE', 'yavir', 'yavir.ps1',
    'start.cmd', 'stop.cmd', 'backup.cmd', 'update.cmd', 'restore.cmd')
$Utf8 = New-Object System.Text.UTF8Encoding $false

function Write-Step([string] $Text) {
    Write-Host $Text -ForegroundColor Cyan
}

function Exit-WithError([string] $Text) {
    Write-Host "Помилка: $Text" -ForegroundColor Red
    exit 1
}

# Runs docker with its output on the screen and stops on a failure.
function Invoke-Docker {
    & docker @args | Out-Host
    if ($LASTEXITCODE -ne 0) {
        Exit-WithError "команда «docker $($args -join ' ')» не вдалася (код $LASTEXITCODE): подробиці вище."
    }
}

# --- .env ------------------------------------------------------------------------------------

function Get-EnvValue([string] $Key) {
    if (-not (Test-Path -LiteralPath '.env')) {
        return ''
    }
    $line = Get-Content -LiteralPath '.env' -Encoding UTF8 | Where-Object { $_ -like "$Key=*" } | Select-Object -Last 1
    if ($line) {
        return $line.Substring($Key.Length + 1)
    }
    return ''
}

function Set-EnvValue([string] $Key, [string] $Value) {
    $lines = New-Object System.Collections.Generic.List[string]
    $found = $false
    foreach ($line in (Get-Content -LiteralPath '.env' -Encoding UTF8)) {
        if ($line -like "$Key=*") {
            $lines.Add("$Key=$Value")
            $found = $true
        }
        else {
            $lines.Add($line)
        }
    }
    if (-not $found) {
        $lines.Add("$Key=$Value")
    }
    # Docker Compose reads .env as UTF-8 without a byte order mark.
    [System.IO.File]::WriteAllText((Join-Path $PSScriptRoot '.env'), (($lines -join "`n") + "`n"), $Utf8)
}

# Up to v1.1.1 the settings were called CRM_VERSION and so on. Renames them, commented examples included,
# from one prefix to the other; a setting that already has the new name stays.
function Rename-EnvKeys([string] $From, [string] $To) {
    $lines = @(Get-Content -LiteralPath '.env' -Encoding UTF8)
    $changed = $false
    foreach ($key in @('VERSION', 'IMAGES', 'DOMAIN', 'BIND', 'WEB_URL', 'API_URL')) {
        if (@($lines | Where-Object { $_ -like "$To$key=*" }).Count -gt 0) {
            continue
        }
        for ($i = 0; $i -lt $lines.Count; $i++) {
            foreach ($prefix in @('', '# ')) {
                if ($lines[$i] -like "$prefix$From$key=*") {
                    $lines[$i] = $prefix + $To + $lines[$i].Substring($prefix.Length + $From.Length)
                    $changed = $true
                }
            }
        }
    }
    if ($changed) {
        [System.IO.File]::WriteAllText((Join-Path $PSScriptRoot '.env'), (($lines -join "`n") + "`n"), $Utf8)
    }
}

function New-RandomHex([int] $Bytes) {
    $buffer = New-Object byte[] $Bytes
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $generator.GetBytes($buffer)
    $generator.Dispose()
    return -join ($buffer | ForEach-Object { $_.ToString('x2') })
}

# --- Checks ----------------------------------------------------------------------------------

function Test-DockerEngine {
    $null = & docker info --format '{{.ServerVersion}}' 2>$null
    return ($LASTEXITCODE -eq 0)
}

function Assert-Docker {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        Exit-WithError "не знайдено Docker Desktop. Встановіть його й запустіть цей файл знову: $Docs"
    }
    if (Test-DockerEngine) {
        return
    }
    $candidates = @(
        (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\Docker Desktop.exe'))
    $desktop = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($desktop) {
        Write-Step 'Запускаю Docker Desktop…'
        Start-Process -FilePath $desktop
    }
    $deadline = (Get-Date).AddMinutes(3)
    while (-not (Test-DockerEngine)) {
        if ((Get-Date) -gt $deadline) {
            Exit-WithError 'Docker Desktop не відповідає. Запустіть його, дочекайтеся, поки він запрацює, і повторіть.'
        }
        Start-Sleep -Seconds 3
    }
}

function Assert-Installed {
    if (-not (Test-Path -LiteralPath '.env')) {
        Exit-WithError 'CRM у цій теці ще не запускали: спершу start.cmd.'
    }
    # The scripts up to v1.1.1 left the old names in .env.
    Rename-EnvKeys 'CRM_' 'YAVIR_'
}

# Creates .env on the first run; returns $true then.
function Initialize-Installation {
    if (Test-Path -LiteralPath '.env') {
        Rename-EnvKeys 'CRM_' 'YAVIR_'
        return $false
    }
    $version = ''
    if (Test-Path -LiteralPath 'VERSION') {
        $version = (Get-Content -LiteralPath 'VERSION' -TotalCount 1).Trim()
    }
    if (-not $version) {
        Exit-WithError "невідома версія: у теці немає файлу VERSION. Завантажте набір зі сторінки релізів: https://github.com/$Repo/releases"
    }
    $null = & docker volume inspect yavir_db_data 2>$null
    if ($LASTEXITCODE -eq 0) {
        Exit-WithError 'цей Docker уже має базу CRM (том yavir_db_data) від іншої інсталяції. Щоб не втратити її дані, запуск зупинено.'
    }
    Copy-Item -LiteralPath '.env.example' -Destination '.env'
    Set-EnvValue 'YAVIR_VERSION' $version
    Set-EnvValue 'COMPOSE_FILE' $ComposeFiles
    Set-EnvValue 'COMPOSE_PATH_SEPARATOR' ':'
    Set-EnvValue 'POSTGRES_PASSWORD' (New-RandomHex 24)
    Set-EnvValue 'JWT_SECRET' (New-RandomHex 32)
    Set-EnvValue 'ACTION_TOKEN_SECRET' (New-RandomHex 32)
    New-Item -ItemType Directory -Force -Path 'backups' | Out-Null
    return $true
}

function Get-RunningVersion {
    $json = & docker compose exec -T api wget -qO- http://127.0.0.1:8080/api/v1/system/status 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $json) {
        return ''
    }
    try {
        return (($json -join "`n") | ConvertFrom-Json).version
    }
    catch {
        return ''
    }
}

# --- Backups ---------------------------------------------------------------------------------

function Get-Backups {
    if (-not (Test-Path -LiteralPath 'backups')) {
        return @()
    }
    return @(Get-ChildItem -LiteralPath 'backups' -Directory |
        Where-Object { $_.Name -match $BackupName -and (Test-Path -LiteralPath (Join-Path $_.FullName 'meta.json')) } |
        Sort-Object Name)
}

function Get-LatestBackup {
    $all = @(Get-Backups)
    if ($all.Count -gt 0) {
        return $all[-1].Name
    }
    return ''
}

function Show-Backups {
    $all = @(Get-Backups)
    if ($all.Count -eq 0) {
        Write-Host 'Копій ще немає.'
        return
    }
    foreach ($dir in $all) {
        $size = (Get-ChildItem -LiteralPath $dir.FullName -Recurse -File -Force | Measure-Object -Property Length -Sum).Sum
        $meta = Get-Content -LiteralPath (Join-Path $dir.FullName 'meta.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        Write-Host ('{0}  {1,8:N1} МБ  версія {2,-10} {3}' -f $dir.Name, ($size / 1MB), $meta.version, $meta.kind)
    }
}

# Creates a backup through the backup service and returns its name.
function New-Backup([string] $Kind) {
    Invoke-Docker compose up -d --wait db backup
    $output = & docker compose exec -T backup sh /usr/local/bin/yavir-backup now $Kind
    if ($LASTEXITCODE -ne 0 -or -not $output) {
        Exit-WithError 'не вдалося зробити копію: подробиці вище.'
    }
    return (@($output)[-1]).Trim()
}

function Restore-Backup([string] $Name) {
    Invoke-Docker compose up -d --wait db backup
    Invoke-Docker compose stop api web
    Invoke-Docker compose exec -T backup sh /usr/local/bin/yavir-backup restore $Name
}

# --- Commands --------------------------------------------------------------------------------

function Open-Browser {
    if ($env:YAVIR_NO_BROWSER -ne '1') {
        Start-Process $WebUrl
    }
}

function Invoke-Start {
    Assert-Docker
    $first = Initialize-Installation
    if ($first) {
        Write-Step 'Перший запуск: завантажую CRM. Це може тривати кілька хвилин…'
    }
    else {
        Write-Step 'Запускаю CRM…'
    }
    # Images that are not on this computer yet are downloaded first.
    Invoke-Docker compose up -d --wait
    Write-Host "Працює: $WebUrl"
    if ($first) {
        Write-Host 'У браузері створіть адміністратора: з його e-mail і паролем ви входитимете в CRM.'
    }
    Open-Browser
}

function Invoke-Stop {
    Assert-Docker
    Assert-Installed
    Invoke-Docker compose stop
    Write-Host 'CRM зупинено. Дані збережено; запустити знову — start.cmd.'
}

function Show-Status {
    Assert-Docker
    Assert-Installed
    Invoke-Docker compose ps
    Write-Host ''
    Write-Host "Адреса: $WebUrl"
    Write-Host "Версія: $(Get-RunningVersion) (у .env: $(Get-EnvValue 'YAVIR_VERSION'))"
    Write-Host "Остання копія: $(Get-LatestBackup)"
}

function Invoke-Backup {
    Assert-Docker
    Assert-Installed
    $name = New-Backup 'manual'
    Write-Host "Копія: $(Join-Path $PSScriptRoot "backups\$name")"
}

function Invoke-Restore([string] $Name) {
    Assert-Docker
    Assert-Installed
    if (-not $Name) {
        Show-Backups
        $Name = Read-Host 'Назва копії для відновлення (Enter — найновіша)'
        if (-not $Name) {
            $Name = 'latest'
        }
    }
    if ($Name -eq 'latest') {
        $Name = Get-LatestBackup
    }
    $folder = Join-Path $PSScriptRoot "backups\$Name"
    if (-not $Name -or -not (Test-Path -LiteralPath "$folder\meta.json") -or -not (Test-Path -LiteralPath "$folder\db.dump")) {
        Exit-WithError "немає завершеної копії backups\$Name"
    }
    if (-not $Yes) {
        $answer = Read-Host "Дані CRM буде замінено даними з копії $Name. Продовжити? (так/ні)"
        if (@('так', 'т', 'y', 'yes') -notcontains $answer.Trim().ToLower()) {
            Exit-WithError 'скасовано.'
        }
    }
    Write-Step 'Роблю копію поточного стану на випадок помилки…'
    $safety = New-Backup 'pre-restore'
    Write-Host "Копія поточного стану: backups\$safety"
    Restore-Backup $Name
    Invoke-Docker compose up -d --wait
    Write-Host "Відновлено з копії $Name."
}

function Invoke-Update([string] $Target) {
    Assert-Docker
    Assert-Installed
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $current = Get-EnvValue 'YAVIR_VERSION'
    if (-not $Target) {
        try {
            $Target = (Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases/latest" -UseBasicParsing).tag_name
        }
        catch {
            Exit-WithError "не вдалося дізнатися найновішу версію: $($_.Exception.Message)"
        }
    }
    $Target = $Target.TrimStart('v')
    if ($Target -eq $current) {
        Write-Host "Уже встановлено версію $current."
        return
    }

    Write-Step "Оновлення $current → $Target"
    $temp = Join-Path ([System.IO.Path]::GetTempPath()) ('yavir-' + [guid]::NewGuid())
    New-Item -ItemType Directory -Path $temp | Out-Null
    try {
        $zip = Join-Path $temp 'kit.zip'
        # YAVIR_KIT_URL replaces the release download, e.g. for a mirror or a test.
        $url = $env:YAVIR_KIT_URL
        if (-not $url) {
            $url = "https://github.com/$Repo/releases/download/v$Target/yavir.zip"
        }
        Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing
        Expand-Archive -LiteralPath $zip -DestinationPath $temp
    }
    catch {
        Exit-WithError "не вдалося завантажити набір версії ${Target}: $($_.Exception.Message)"
    }
    $kit = Join-Path $temp 'yavir'
    if (-not (Test-Path -LiteralPath (Join-Path $kit 'compose.yaml'))) {
        Exit-WithError "у наборі версії $Target немає compose.yaml"
    }

    Write-Step 'Роблю резервну копію перед оновленням…'
    $name = New-Backup 'pre-update'
    Write-Host "Копія: backups\$name"

    $rollback = Join-Path $PSScriptRoot '.rollback'
    Remove-Item -LiteralPath $rollback -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Path $rollback | Out-Null
    foreach ($file in ($KitFiles + '.env')) {
        if (Test-Path -LiteralPath $file) {
            Copy-Item -LiteralPath $file -Destination $rollback
        }
    }
    foreach ($file in $KitFiles) {
        $source = Join-Path $kit $file
        if (Test-Path -LiteralPath $source) {
            Copy-Item -LiteralPath $source -Destination $PSScriptRoot -Force
        }
    }
    if (Select-String -LiteralPath 'compose.yaml' -Pattern 'YAVIR_VERSION' -SimpleMatch -Quiet) {
        Set-EnvValue 'YAVIR_VERSION' $Target
    }
    else {
        # A kit up to v1.1.1 reads the settings under their old names.
        Rename-EnvKeys 'YAVIR_' 'CRM_'
        Set-EnvValue 'CRM_VERSION' $Target
    }
    if (-not (Get-EnvValue 'ACTION_TOKEN_SECRET')) {
        Set-EnvValue 'ACTION_TOKEN_SECRET' (Get-EnvValue 'JWT_SECRET')
    }

    & docker compose pull | Out-Host
    $ok = $LASTEXITCODE -eq 0
    if ($ok) {
        & docker compose up -d --wait --wait-timeout 300 --remove-orphans | Out-Host
        $ok = $LASTEXITCODE -eq 0
    }
    if ($ok) {
        $ok = (Get-RunningVersion) -eq $Target
    }
    if ($ok) {
        Remove-Item -LiteralPath $rollback, $temp -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Оновлено до версії $Target."
        return
    }

    Write-Host "Версія $Target не запустилася. Повертаю версію $current і дані з копії $name…" -ForegroundColor Yellow
    foreach ($file in ($KitFiles + '.env')) {
        $saved = Join-Path $rollback $file
        if (Test-Path -LiteralPath $saved) {
            Copy-Item -LiteralPath $saved -Destination $PSScriptRoot -Force
        }
    }
    Restore-Backup $name
    Invoke-Docker compose up -d --wait --remove-orphans
    Remove-Item -LiteralPath $rollback, $temp -Recurse -Force -ErrorAction SilentlyContinue
    Exit-WithError "оновлення до $Target не вдалося; працює версія $current з даними на момент копії $name."
}

switch ($Command) {
    'start' { Invoke-Start }
    'stop' { Invoke-Stop }
    'status' { Show-Status }
    'backup' { Invoke-Backup }
    'backups' { Show-Backups }
    'restore' { Invoke-Restore $Argument }
    'update' { Invoke-Update $Argument }
    'logs' {
        Assert-Docker
        Assert-Installed
        if ($Argument) { & docker compose logs --follow --tail=200 $Argument } else { & docker compose logs --follow --tail=200 }
    }
    default { Exit-WithError "невідома команда: $Command (start, stop, status, backup, backups, restore, update, logs)" }
}
