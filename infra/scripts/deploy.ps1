<#
.SYNOPSIS
    Despliegue local en la laptop con Docker Desktop (Windows).

.DESCRIPTION
    Equivalente a deploy.sh, pero usa docker-compose.yml + docker-compose.override.yml:
    publica los puertos de las bases de datos en 127.0.0.1 para las herramientas de desarrollo.

    Si la política de ejecución bloquea los scripts, ejecutar así:
      powershell -ExecutionPolicy Bypass -File infra\scripts\deploy.ps1 core

.EXAMPLE
    infra\scripts\deploy.ps1 core
    infra\scripts\deploy.ps1 full
    infra\scripts\deploy.ps1 status
    infra\scripts\deploy.ps1 logs sample
    infra\scripts\deploy.ps1 down
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('infra', 'core', 'full', 'status', 'logs', 'down')]
    [string] $Action,

    [Parameter(Position = 1)]
    [string] $Service
)

$ErrorActionPreference = 'Stop'
$infraDir = Split-Path -Parent $PSScriptRoot
Set-Location $infraDir

function Fail([string] $message) { Write-Error "ERROR: $message"; exit 1 }

function Test-Tools {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { Fail 'Docker no está instalado.' }
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { Fail 'Docker Desktop no está en ejecución. Inícielo y vuelva a intentarlo.' }
}

function Test-EnvFile {
    if (-not (Test-Path .env)) {
        Fail 'No existe infra\.env. Cree uno con: Copy-Item infra\.env.example infra\.env y cambie las contraseñas.'
    }
    if (Select-String -Path .env -Pattern '^(MSSQL_SA_PASSWORD|REDIS_PASSWORD|RABBITMQ_PASSWORD)=Cambiar' -Quiet) {
        Write-Warning 'infra\.env todavía tiene las contraseñas de ejemplo. Aceptable solo en desarrollo local.'
    }
}

# Memoria asignada a Docker Desktop (en Windows la define WSL2, no la RAM total de la laptop).
function Test-Memory([int] $requiredMb) {
    $totalMb = [int]([long](docker info --format '{{.MemTotal}}') / 1MB)
    Write-Host "Memoria de Docker: $totalMb MB, necesaria: $requiredMb MB."
    if ($totalMb -lt $requiredMb) {
        Fail "Docker Desktop tiene $totalMb MB y el perfil necesita $requiredMb MB. Aumente la memoria de WSL2 (.wslconfig)."
    }
}

function Invoke-Up([string] $composeProfile, [int] $replicas, [int] $requiredMb) {
    Test-Tools
    Test-EnvFile
    Test-Memory $requiredMb
    Write-Host "Desplegando perfil '$composeProfile' (réplicas de Sample: $replicas)..."
    $env:SAMPLE_REPLICAS = "$replicas"
    try {
        docker compose --profile $composeProfile up -d --build --remove-orphans
        if ($LASTEXITCODE -ne 0) { Fail 'docker compose up falló.' }
        docker compose --profile $composeProfile ps
    }
    finally {
        Remove-Item Env:SAMPLE_REPLICAS -ErrorAction SilentlyContinue
    }
}

switch ($Action) {
    'infra'  { Invoke-Up 'infra' 1 4608 }
    'core'   { Invoke-Up 'core'  1 5120 }
    'full'   { Invoke-Up 'full'  2 5376 }
    'status' { Test-Tools; docker compose --profile full ps }
    'logs'   { Test-Tools; if ($Service) { docker compose --profile full logs --tail 200 -f $Service } else { docker compose --profile full logs --tail 200 -f } }
    'down'   { Test-Tools; docker compose --profile full down --remove-orphans }
}
