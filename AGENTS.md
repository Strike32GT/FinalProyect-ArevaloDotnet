# Orquestación de agentes para Riku

Estas instrucciones aplican a todo el repositorio. Las instrucciones del usuario y del sistema tienen prioridad.

## Contexto que debe leerse

Antes de modificar archivos:

1. Leer `MEMORY.md` para conocer decisiones y estado actual.
2. Leer la fuente técnica correspondiente:
   - Arquitectura o estructura: `ARCHIDECTURE.md`.
   - Entidades, relaciones o EF Core: `DATABASE.md`.
   - patrones y ubicación de responsabilidades: `PTR_DESIGN.md`.
3. Consultar `COMMANDS.md` antes de ejecutar herramientas del proyecto.
4. Consultar `COMMIT.md` antes de preparar commits.

`MEMORY.md` resume el contexto, pero no reemplaza los documentos técnicos. Si existe una contradicción, se corrige la memoria después de respetar la fuente técnica.

## Selección de skills

Las skills están instaladas en `.agents/skills/`. El agente debe leer completamente el `SKILL.md` aplicable antes de actuar.

| Contexto | Skill | Cuándo utilizarla |
|---|---|---|
| `frontend-riku/` | `vercel-react-best-practices` | Crear, revisar o refactorizar componentes, hooks, obtención de datos, estado o rendimiento React. |
| Transiciones React | `vercel-react-view-transitions` | Solo cuando se soliciten transiciones de página, elementos compartidos, animaciones de entrada/salida o reordenamientos. |
| `backend-riku/` | `aspnet-core` | Crear o revisar API, middleware, DI, configuración, autenticación, EF Core, pruebas o despliegue ASP.NET Core. |
| Código C#/.NET | `dotnet-best-practices` | Revisión complementaria de calidad después de aplicar la skill de ASP.NET Core. Usar solamente reglas pertinentes al proyecto. |
| Diagramas | `archify` | Crear o actualizar ERD, arquitectura, secuencias, flujos, estados o diagramas interactivos. |

No aplicar instrucciones irrelevantes de una skill. En particular, no agregar Semantic Kernel, localización, factories, repositorios genéricos ni dependencias porque una guía los mencione si el caso de uso no los requiere. Cuando una recomendación genérica contradiga `ARCHIDECTURE.md`, `DATABASE.md` o `PTR_DESIGN.md`, prevalece la decisión documentada del proyecto.

## Reglas por área

### Frontend

- Mantener React, TypeScript y Vite.
- Organizar el código por features y componentes reutilizables.
- Las reglas de precios, cupos, reserva y autorización pertenecen al backend.
- No introducir Next.js ni un segundo backend sin modificar previamente la arquitectura aprobada.
- Ejecutar al menos lint y build después de cambios de código.

### Backend

- Implementar un monolito modular, no microservicios.
- Mantener los módulos definidos en `ARCHIDECTURE.md`.
- Usar .NET 10, ASP.NET Core, EF Core y SQL Server.
- Mantener reglas de dominio fuera de controllers y adaptadores.
- Evitar un repositorio genérico que duplique `DbContext` y `DbSet`.
- Ejecutar build, formato verificable y pruebas aplicables después de cambios.

### Base de datos

- Antes de cambiar entidades o migraciones, revisar `DATABASE.md`.
- Todo cambio de tablas, columnas, índices o cardinalidades actualiza:
  1. El Mermaid de `DATABASE.md`.
  2. La explicación textual.
  3. El candidato y HTML de Archify en `docs/diagrams/database/`.
- No aplicar una migración que contradiga el modelo documentado.

### Diagramas

- Para un ERD, usar la skill `archify` con todas las columnas físicas, tipos, PK, FK, claves únicas y cardinalidades.
- Validar el artefacto mediante el comando `finalize` de Archify.
- Conservar un enlace estable desde el documento Markdown hacia el HTML interactivo.
- Mermaid comunica una vista rápida; Archify contiene la vista detallada y explorable.

## Sincronización documental

- Cambio persistente de arquitectura: actualizar `ARCHIDECTURE.md` y `MEMORY.md`.
- Cambio de modelo relacional: actualizar `DATABASE.md`, Archify y `MEMORY.md` si afecta el alcance.
- Cambio de patrón: actualizar `PTR_DESIGN.md`.
- Nuevo script, herramienta o ruta ejecutable: actualizar `COMMANDS.md`.
- Nueva regla de staging o mensajes: actualizar `COMMIT.md`.
- Cambio de instalación, ejecución o alcance: actualizar `README.md`.

## Monorepo y arquitectura

`frontend-riku/` y `backend-riku/` vivirán en el mismo repositorio. Eso es una organización monorepo.

El backend se ejecutará como una sola aplicación con módulos internos. Eso es una arquitectura de monolito modular. No utilizar ambos términos como sinónimos.

## Commits

- Seguir `COMMIT.md`.
- No usar `git add .`, `git add src/` ni una carpeta global que mezcle propósitos.
- Revisar el diff staged antes de cada commit.
- Crear commits locales solo con archivos del apartado trabajado.
- No incluir cambios preexistentes del usuario.
- Nunca incluir `.agents/` en staging ni en un commit. La carpeta se mantiene sin ignorar para que sus skills sigan siendo legibles.
- No ejecutar `git push` salvo solicitud explícita.

## Seguridad y memoria

- No escribir secretos, contraseñas, tokens ni cadenas de conexión reales en archivos versionados.
- Utilizar variables de entorno o secretos de usuario para configuración sensible.
- No registrar datos personales reales en ejemplos o datos iniciales.
- Actualizar `MEMORY.md` al finalizar una etapa significativa, manteniéndolo breve y vigente.

