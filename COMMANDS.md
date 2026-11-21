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

## Backend

Requisitos: SDK .NET 10, Docker y la herramienta `dotnet-ef` (`dotnet tool install --global dotnet-ef`). Más detalle en [backend-riku/README.md](backend-riku/README.md).

### Restaurar, compilar y ejecutar

```powershell
dotnet restore backend-riku/Riku.sln
dotnet build backend-riku/Riku.sln --no-restore
dotnet run --project backend-riku/src/Riku.Api/Riku.Api.csproj
```

La ejecución local necesita la cadena `ConnectionStrings:Riku` en secretos de usuario o variable de entorno:

```powershell
dotnet user-secrets set "ConnectionStrings:Riku" "Server=127.0.0.1,1433;Database=Riku;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=true" --project backend-riku/src/Riku.Api
```

Documentación interactiva en desarrollo: `http://localhost:5181/scalar/v1`.

### Pruebas y formato

Las pruebas de integración levantan un SQL Server temporal con Testcontainers, por lo que Docker debe estar en ejecución.

```powershell
dotnet test backend-riku/Riku.sln
dotnet test backend-riku/tests/Riku.UnitTests/Riku.UnitTests.csproj
dotnet format backend-riku/Riku.sln --verify-no-changes
dotnet build backend-riku/Riku.sln -c Release
```

### Entity Framework Core

La fábrica de diseño lee `ConnectionStrings__Riku` del entorno, por lo que no requiere levantar la API.

```powershell
dotnet ef migrations add <Nombre> --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj --output-dir Persistence/Migrations
dotnet ef migrations list --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj
dotnet ef database update --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj
dotnet ef migrations script --idempotent --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj -o riku-migrations.sql
dotnet ef migrations bundle --project backend-riku/src/Riku.Infrastructure/Riku.Infrastructure.csproj -o efbundle.exe
```

No crear ni aplicar migraciones si `DATABASE.md` no refleja previamente el cambio del modelo.

## Docker Compose

`docker-compose.yml` define `sqlserver` y `api`. Antes de usarlo:

```powershell
Copy-Item .env.example .env
```

Completa en `.env` al menos `MSSQL_SA_PASSWORD`, `JWT_SIGNING_KEY`, `ADMIN_EMAIL` y `ADMIN_PASSWORD`. Para generar una clave JWT:

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

### Solo SQL Server (desarrollo con `dotnet run`)

```powershell
docker compose up -d sqlserver
docker compose logs sqlserver
docker compose stop sqlserver
```

### Stack completo (producción o prueba integral)

```powershell
docker compose up -d --build
docker compose ps
docker compose logs -f api
```

Para detener todos los servicios sin eliminar volúmenes:

```powershell
docker compose stop
```

Para eliminar contenedores y la base de datos local (irreversible):

```powershell
docker compose down -v
```

Las credenciales se configuran mediante `.env` (ignorado por Git), variables de entorno o secretos de usuario. Nunca se registran contraseñas reales en Markdown ni en `appsettings.json` versionado.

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
$env:BASE_URL = "http://localhost:8080"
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

