#!/usr/bin/env bash
# Despliegue de pruebas en la VM Ubuntu (Docker Engine + plugin de Compose).
#
# Uso (desde cualquier carpeta):
#   infra/scripts/deploy.sh infra    # solo infraestructura
#   infra/scripts/deploy.sh core     # infraestructura + Gateway + 1 Sample
#   infra/scripts/deploy.sh full     # igual que core, con 2 réplicas de Sample
#   infra/scripts/deploy.sh status   # estado de los contenedores
#   infra/scripts/deploy.sh logs [servicio]
#   infra/scripts/deploy.sh down     # detiene todo (conserva los datos)
#
# Usa SOLO docker-compose.yml: en la VM no se publican los puertos de las bases de datos.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
INFRA_DIR="$(dirname "$SCRIPT_DIR")"
cd "$INFRA_DIR"

COMPOSE=(docker compose -f docker-compose.yml)
ACTION="${1:-}"

fail() { echo "ERROR: $*" >&2; exit 1; }
warn() { echo "AVISO: $*" >&2; }

require_tools() {
  command -v docker >/dev/null 2>&1 || fail "Docker no está instalado. Ver docs/05-infraestructura-contenedores/despliegue.md."
  docker compose version >/dev/null 2>&1 || fail "Falta el plugin 'docker compose'."
  docker info >/dev/null 2>&1 || fail "No hay acceso al motor de Docker (¿servicio detenido o usuario fuera del grupo 'docker'?)."
}

require_env() {
  [[ -f .env ]] || fail "No existe infra/.env. Cree uno con: cp infra/.env.example infra/.env y cambie las contraseñas."
  if grep -Eq '^(MSSQL_SA_PASSWORD|REDIS_PASSWORD|RABBITMQ_PASSWORD)=Cambiar' .env; then
    fail "infra/.env todavía tiene las contraseñas de ejemplo. Cámbielas antes de desplegar."
  fi
}

# Memoria necesaria (MB) = suma de los límites de los contenedores del perfil + 1024 MB para el sistema.
check_memory() {
  local required_mb="$1"
  local total_mb available_mb
  total_mb=$(awk '/MemTotal/ { printf "%d", $2 / 1024 }' /proc/meminfo)
  available_mb=$(awk '/MemAvailable/ { printf "%d", $2 / 1024 }' /proc/meminfo)

  echo "Memoria: total ${total_mb} MB, disponible ${available_mb} MB, necesaria ${required_mb} MB."
  (( total_mb >= required_mb )) || fail "La máquina tiene ${total_mb} MB y el perfil necesita ${required_mb} MB. SQL Server requiere al menos 2 GB."

  # Si SQL Server ya está corriendo, su memoria ya está en uso y la cifra "disponible" no aplica.
  if ! "${COMPOSE[@]}" ps --status running --services 2>/dev/null | grep -qx sqlserver; then
    (( available_mb >= required_mb - 1024 )) || warn "Hay poca memoria disponible (${available_mb} MB). Pueden fallar contenedores."
  fi
}

up() {
  local profile="$1" replicas="$2" required_mb="$3"
  require_tools
  require_env
  check_memory "$required_mb"
  echo "Desplegando perfil '${profile}' (réplicas de Sample: ${replicas})..."
  SAMPLE_REPLICAS="$replicas" "${COMPOSE[@]}" --profile "$profile" up -d --build --remove-orphans
  "${COMPOSE[@]}" --profile "$profile" ps
}

case "$ACTION" in
  infra) up infra 1 4608 ;;   # 3584 MB de contenedores + 1024
  core)  up core  1 5120 ;;   # 4096 + 1024
  full)  up full  2 5376 ;;   # 4352 + 1024
  status)
    require_tools
    "${COMPOSE[@]}" --profile full ps ;;
  logs)
    require_tools
    "${COMPOSE[@]}" --profile full logs --tail 200 -f ${2:+"$2"} ;;
  down)
    require_tools
    "${COMPOSE[@]}" --profile full down --remove-orphans ;;
  *)
    sed -n '2,12p' "$0"
    exit 1 ;;
esac
