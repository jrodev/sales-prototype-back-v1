# 1. Prueba de humo del flujo completo

## 1.1 Script

1.1.1 `infra/scripts/smoke-test.ps1` recorre el flujo completo a través del Gateway y escribe una línea por prueba, con `OK` o `FALLO`. Devuelve código de salida 1 si alguna falla.

```powershell
powershell -ExecutionPolicy Bypass -File infra\scripts\smoke-test.ps1
# Opcional: otra dirección o más tiempo de espera
powershell -ExecutionPolicy Bypass -File infra\scripts\smoke-test.ps1 -BaseUrl http://192.168.1.50:8080 -WaitSeconds 30
```

1.1.2 Requiere el perfil `core` o `full` levantado. También sirve para la VM, pasando su IP en `-BaseUrl`.

1.1.3 Es una prueba manual de verificación, no una prueba automática del CI. Las pruebas automáticas exigidas por los requisitos son las del grupo 7.

## 1.2 Pruebas

| N.º | Prueba | Qué demuestra | Requisito |
|---|---|---|---|
| P1 | `GET /health/live` del Gateway | El Gateway responde | 1.4.8.2 |
| P2 | `GET` sin `X-Tenant-Id` → 400 | Se rechazan peticiones sin tenant | 1.4.7.2 |
| P3 | `GET` con tenant que no es GUID → 400 | Se rechazan tenants inválidos | 1.4.7.2 |
| P4 | `POST` con nombre vacío y precio negativo → 400 con errores de `Name` y `Price` | Validación antes del handler, con ProblemDetails | 1.4.3.5, 1.4.8.3 |
| P5 | `POST` válido en el tenant A → 201 con `id` | Escritura en SQL Server | 1.4.3.2 |
| P6 | La respuesta trae el mismo `X-Correlation-Id` enviado | Correlación de punta a punta | 1.4.2.4 |
| P7 | El ítem aparece en el `GET` del tenant A | Comando, evento por outbox, RabbitMQ, consumidor, MongoDB y consulta | 1.4.3.4, 1.4.3.6 |
| P8 | El `GET` del tenant B no devuelve el ítem | Aislamiento entre tenants en el modelo de lectura | 1.4.7.4, 1.4.7.6 |
| P9 | El ítem tiene el nombre y el precio enviados | Los datos sobreviven al paso por SQL, el evento y MongoDB | 1.4.3.6 |

## 1.3 Consistencia eventual en P7

1.3.1 El `GET` lee de MongoDB, que se actualiza cuando llega el evento. Por eso P7 repite la consulta cada 0,5 segundos hasta que aparece el ítem, con un máximo de 20 segundos (`-WaitSeconds`). El detalle informa cuánto tardó.

1.3.2 La caché de Redis no oculta el ítem nuevo: el consumidor invalida la caché del tenant al actualizar MongoDB. Desde el grupo 7 lo hace incrementando la versión de la clave, en lugar de borrarla.

```mermaid
sequenceDiagram
    participant T as smoke-test.ps1
    participant G as Gateway :8080
    participant S as sample
    participant Q as RabbitMQ
    participant M as MongoDB
    T->>G: POST /api/sample/items (tenant A)
    G->>S: reenvía con X-Correlation-Id
    S-->>T: 201 { id }
    S-)Q: SampleItemCreated (outbox)
    loop cada 0,5 s, máximo 20 s
        T->>G: GET /api/sample/items (tenant A)
        G->>S: reenvía
        S->>M: consulta filtrada por tenant
        S-->>T: lista
    end
    Q-)S: entrega al consumidor
    S->>M: upsert e invalidación de caché
```
