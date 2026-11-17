# Comandos del proyecto Riku

Los ejemplos están escritos para PowerShell y se ejecutan desde la raíz del repositorio, salvo indicación contraria.

## Frontend disponible actualmente

### Instalar dependencias reproducibles

```powershell
Set-Location frontend-riku
npm ci
```

### Ejecutar en desarrollo

```powershell
Set-Location frontend-riku
npm run dev
```

### Calidad y compilación

```powershell
Set-Location frontend-riku
npm run lint
npm run build
```

### Revisar la compilación localmente

```powershell
Set-Location frontend-riku
npm run preview
```

`frontend-riku/package.json` todavía no contiene un script de pruebas. No ejecutar `npm test` hasta incorporar y configurar un framework de pruebas.

## Backend futuro

> Estos comandos se habilitarán cuando exista `backend-riku/Riku.sln`.

### Restaurar, compilar y ejecutar

```powershell
dotnet restore backend-riku/Riku.sln
dotnet build backend-riku/Riku.sln --no-restore
dotnet run --project backend-riku/src/Riku.Api/Riku.Api.csproj
```

### Pruebas y formato

```powershell
dotnet test backend-riku/Riku.sln --no-build
dotnet format backend-riku/Riku.sln --verify-no-changes
```

### Entity Framework Core

> Requiere la herramienta `dotnet-ef` y los proyectos de infraestructura y API creados.

```powershell
dotnet ef migrations add InitialCreate --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj --startup-project backend-riku/src/Riku.Api/Riku.Api.csproj --output-dir Persistence/Migrations
dotnet ef database update --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj --startup-project backend-riku/src/Riku.Api/Riku.Api.csproj
dotnet ef migrations list --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj --startup-project backend-riku/src/Riku.Api/Riku.Api.csproj
```

No crear ni aplicar migraciones si `DATABASE.md` no refleja previamente el cambio del modelo.

## SQL Server con Docker

> Estos comandos se habilitarán cuando exista `docker-compose.yml` con el servicio `sqlserver`.

```powershell
docker compose up -d sqlserver
docker compose ps
docker compose logs sqlserver
docker compose stop sqlserver
```

Para detener todos los servicios sin eliminar volúmenes:

```powershell
docker compose stop
```

Las credenciales deben configurarse mediante variables de entorno locales y un archivo ignorado por Git. Nunca se registran contraseñas reales en Markdown ni en `appsettings.json` versionado.

## Pruebas de rendimiento

La ruta prevista para escenarios es:

```text
tests/performance/
├── smoke.js
├── reservations-load.js
└── ticket-validation-load.js
```

> Los comandos siguientes se habilitarán cuando existan los scripts y la API esté en ejecución.

### Prueba rápida

```powershell
k6 run tests/performance/smoke.js
```

### Carga de reservas

```powershell
$env:BASE_URL = "https://localhost:7001"
k6 run tests/performance/reservations-load.js
```

### Métricas con Prometheus y Grafana

Grafana visualiza métricas, pero no las almacena. El flujo previsto será:

```text
k6 → Prometheus Remote Write → Grafana
```

Cuando `docker-compose.yml` incorpore los servicios `prometheus` y `grafana`:

```powershell
docker compose --profile observability up -d prometheus grafana
$env:K6_PROMETHEUS_RW_SERVER_URL = "http://localhost:9090/api/v1/write"
k6 run -o experimental-prometheus-rw tests/performance/reservations-load.js
```

### Detener observabilidad

```powershell
docker compose stop prometheus grafana
```

## Verificación antes de un commit

```powershell
git status --short
git diff -- <ruta-del-archivo>
git diff --cached --name-only
git diff --cached
```

Las reglas completas de staging y nombres están en [COMMIT.md](COMMIT.md).

