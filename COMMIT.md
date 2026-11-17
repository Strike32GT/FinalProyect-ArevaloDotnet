# Convención de commits de Riku

## Formato obligatorio

```text
{Apartado}({Entorno}): {descripción específica del cambio}
```

Ejemplo:

```text
Hooks(Frontend): Agrega manejo reutilizable de la sesión del usuario
```

La descripción debe expresar qué cambió y usar un verbo concreto. No utilizar mensajes como `cambios`, `actualización`, `fix`, `avance`, `varios` o `final`.

## Entornos permitidos

| Entorno | Uso |
|---|---|
| `Frontend` | Componentes, páginas, hooks, estilos y cliente HTTP de React. |
| `Backend` | Módulos, endpoints, dominio y persistencia .NET. |
| `Database` | Modelo, migraciones, datos iniciales y SQL Server. |
| `Docs` | Documentación técnica o de producto. |
| `Tests` | Pruebas unitarias, integración, navegador o rendimiento. |
| `Infrastructure` | Docker, CI, observabilidad y configuración de despliegue. |
| `Workflow` | Reglas de agentes, memoria y automatización del repositorio. |

`Apartado` identifica el propósito o módulo concreto: `Hooks`, `Api`, `Museums`, `Reservations`, `Ticketing`, `Authentication`, `Database`, `Architecture`, `Performance`, `Agents` o `Project`.

## Staging por propósito

Cada commit debe contener un único propósito. Se agregan archivos explícitos o una subcarpeta concreta cuando todos sus archivos pertenecen al mismo cambio.

Permitido:

```powershell
git add -- frontend-riku/src/hooks/useAuth.ts frontend-riku/src/hooks/useSession.ts
git add -- frontend-riku/src/api/reservations.api.ts
git add -- backend-riku/src/Modules/Reservations/CreateReservation.cs
git add -- tests/performance/reservations-load.js
```

Prohibido:

```powershell
git add .
git add src/
git add frontend-riku/src/
git add backend-riku/
git add .agents/
```

No se considera `src/` un apartado porque contiene funcionalidades con propósitos diferentes.

La carpeta `.agents/` tampoco se agrega ni se ignora. Contiene skills que los agentes deben poder leer, pero no forma parte del código ni de los artefactos versionados del proyecto.

## Flujo obligatorio

1. Revisar todos los cambios:

   ```powershell
   git status --short
   ```

2. Inspeccionar los archivos del apartado:

   ```powershell
   git diff -- frontend-riku/src/hooks/useAuth.ts frontend-riku/src/hooks/useSession.ts
   ```

3. Agregar solamente esos archivos:

   ```powershell
   git add -- frontend-riku/src/hooks/useAuth.ts frontend-riku/src/hooks/useSession.ts
   ```

4. Confirmar el contenido staged:

   ```powershell
   git diff --cached --name-only
   git diff --cached
   ```

5. Crear el commit:

   ```powershell
   git commit -m "Hooks(Frontend): Agrega manejo reutilizable de la sesión"
   ```

6. Confirmar que otros cambios permanezcan intactos:

   ```powershell
   git status --short
   ```

## Ejemplos

```text
Api(Frontend): Integra las consultas del catálogo de museos
Museums(Frontend): Implementa tarjetas y filtros del catálogo
Reservations(Backend): Crea reservas con control transaccional de cupos
Ticketing(Backend): Valida entradas y registra intentos de acceso
Database(Database): Agrega la migración inicial de SQL Server
Performance(Tests): Incorpora el escenario de carga de reservas
Docker(Infrastructure): Configura SQL Server para desarrollo local
Architecture(Docs): Documenta los límites del monolito modular
Agents(Workflow): Actualiza la selección de skills por entorno
```

## Cambios transversales

Si una funcionalidad modifica frontend, backend y pruebas, se divide por propósito:

```text
Reservations(Backend): Expone la creación de reservas
Reservations(Frontend): Integra el formulario con la API
Reservations(Tests): Verifica reservas gratuitas y sin cupo
```

No se separan archivos que dejarían un mismo apartado incompleto o sin compilar. La separación debe conservar commits coherentes y revisables.

## Commits locales

El agente puede crear commits locales cuando la tarea lo solicite. Nunca realizará `git push` salvo autorización explícita. Los cambios preexistentes del usuario se conservan y no se incorporan a un commit ajeno.

