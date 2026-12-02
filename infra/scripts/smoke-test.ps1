<#
.SYNOPSIS
    Prueba de humo del flujo completo a través del Gateway (grupo 6 del Spec 0).

.DESCRIPTION
    Requiere el perfil core o full levantado. Escribe una línea por prueba con OK o FALLO.
    Si la política de ejecución bloquea los scripts:
      powershell -ExecutionPolicy Bypass -File infra\scripts\smoke-test.ps1

.PARAMETER BaseUrl
    Dirección del Gateway. Por defecto http://localhost:8080.

.PARAMETER WaitSeconds
    Tiempo máximo de espera para que el ítem aparezca en el modelo de lectura (consistencia eventual).
#>
param(
    [string] $BaseUrl = 'http://localhost:8080',
    [int] $WaitSeconds = 20
)

$ErrorActionPreference = 'Stop'
$tenantA = '11111111-1111-1111-1111-111111111111'
$tenantB = '22222222-2222-2222-2222-222222222222'
$items = "$BaseUrl/api/sample/items"
$results = New-Object System.Collections.Generic.List[object]

function Add-Result([string] $id, [string] $name, [bool] $ok, [string] $detail) {
    $results.Add([pscustomobject]@{ Id = $id; Prueba = $name; Resultado = $(if ($ok) { 'OK' } else { 'FALLO' }); Detalle = $detail })
}

function Invoke-Api([string] $method, [string] $url, [hashtable] $headers, [string] $body) {
    try {
        $params = @{ Method = $method; Uri = $url; UseBasicParsing = $true; Headers = $headers }
        if ($body) { $params.Body = [Text.Encoding]::UTF8.GetBytes($body); $params.ContentType = 'application/json; charset=utf-8' }
        $r = Invoke-WebRequest @params
        return [pscustomobject]@{ Status = [int]$r.StatusCode; Body = $r.Content; Headers = $r.Headers }
    }
    catch [System.Net.WebException] {
        $resp = $_.Exception.Response
        if (-not $resp) { return [pscustomobject]@{ Status = 0; Body = $_.Exception.Message; Headers = @{} } }
        $reader = New-Object IO.StreamReader($resp.GetResponseStream())
        return [pscustomobject]@{ Status = [int]$resp.StatusCode; Body = $reader.ReadToEnd(); Headers = $resp.Headers }
    }
}

# P1. Salud del Gateway
$r = Invoke-Api GET "$BaseUrl/health/live" @{} $null
Add-Result 'P1' 'Gateway /health/live' ($r.Status -eq 200) "HTTP $($r.Status)"

# P2. Petición sin tenant -> 400 desde el servicio
$r = Invoke-Api GET $items @{} $null
Add-Result 'P2' 'GET sin X-Tenant-Id devuelve 400' ($r.Status -eq 400) "HTTP $($r.Status)"

# P3. Tenant con formato inválido -> 400
$r = Invoke-Api GET $items @{ 'X-Tenant-Id' = 'no-es-un-guid' } $null
Add-Result 'P3' 'GET con tenant inválido devuelve 400' ($r.Status -eq 400) "HTTP $($r.Status)"

# P4. Validación: nombre vacío y precio negativo -> 400 con errores por campo
$r = Invoke-Api POST $items @{ 'X-Tenant-Id' = $tenantA } '{ "name": "", "price": -1 }'
$hasFields = $r.Body -match 'Name' -and $r.Body -match 'Price'
Add-Result 'P4' 'POST inválido devuelve 400 con errores de Name y Price' (($r.Status -eq 400) -and $hasFields) "HTTP $($r.Status)"

# P5. Crear un ítem en el tenant A, con correlación conocida
$name = "Producto prueba $(Get-Date -Format 'HHmmss')"
$correlation = "smoke-$(Get-Date -Format 'HHmmssfff')"
$r = Invoke-Api POST $items @{ 'X-Tenant-Id' = $tenantA; 'X-Correlation-Id' = $correlation } "{ `"name`": `"$name`", `"price`": 25.90 }"
$createdId = $null
if ($r.Status -eq 201) { $createdId = ($r.Body | ConvertFrom-Json).id }
Add-Result 'P5' 'POST válido devuelve 201 con id' (($r.Status -eq 201) -and $createdId) "HTTP $($r.Status), id=$createdId"

$respCorrelation = $r.Headers['X-Correlation-Id']
Add-Result 'P6' 'La respuesta conserva X-Correlation-Id' ($respCorrelation -eq $correlation) "recibido=$respCorrelation"

# P7. Consistencia eventual: esperar a que el ítem aparezca en el modelo de lectura del tenant A
$found = $false
$elapsed = 0
$stopwatch = [Diagnostics.Stopwatch]::StartNew()
while ($stopwatch.Elapsed.TotalSeconds -lt $WaitSeconds -and $createdId) {
    $r = Invoke-Api GET $items @{ 'X-Tenant-Id' = $tenantA } $null
    if ($r.Status -eq 200 -and $r.Body -match [regex]::Escape($createdId)) { $found = $true; break }
    Start-Sleep -Milliseconds 500
}
$elapsed = [Math]::Round($stopwatch.Elapsed.TotalSeconds, 1)
Add-Result 'P7' 'GET del tenant A devuelve el ítem creado (comando -> evento -> MongoDB -> consulta)' $found "visible tras $elapsed s"

# P8. Aislamiento: el tenant B no ve el ítem del tenant A
$r = Invoke-Api GET $items @{ 'X-Tenant-Id' = $tenantB } $null
$leak = $createdId -and ($r.Body -match [regex]::Escape($createdId))
Add-Result 'P8' 'GET del tenant B no devuelve el ítem del tenant A' (($r.Status -eq 200) -and -not $leak) "HTTP $($r.Status)"

# P9. Datos devueltos correctos
$r = Invoke-Api GET $items @{ 'X-Tenant-Id' = $tenantA } $null
$item = $null
if ($r.Status -eq 200) { $item = ($r.Body | ConvertFrom-Json) | Where-Object { $_.id -eq $createdId } }
$okData = $item -and $item.name -eq $name -and [decimal]$item.price -eq [decimal]'25.90'
Add-Result 'P9' 'El ítem tiene el nombre y el precio enviados' ([bool]$okData) "name=$($item.name) price=$($item.price)"

$results | Format-Table -AutoSize | Out-String -Width 250
$failed = @($results | Where-Object { $_.Resultado -eq 'FALLO' }).Count
"Resumen: $($results.Count - $failed) OK, $failed FALLO"
if ($failed -gt 0) { exit 1 }
