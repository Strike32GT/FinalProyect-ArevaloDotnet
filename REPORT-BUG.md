# Reporte de bugs

## Bugs abiertos

### El runner de pruebas .NET no logra iniciar el proceso testhost

- **Identificador:** BUG-2026-007
- **Fecha:** 2026-11-29
- **Entorno afectado:** pruebas .NET locales de `backend-riku/`.
- **Síntoma:** `dotnet test` detecta la DLL de pruebas pero termina tras 90 segundos indicando que `vstest.console` no pudo conectarse con `testhost`.
- **Causa raíz:** pendiente de diagnóstico del SDK/runtime .NET instalado; ocurre antes de ejecutar las pruebas y no expone fallas de los casos de prueba.
- **Solución:** pendiente; se debe reparar o reinstalar el SDK .NET 10 y repetir las pruebas.
- **Verificación:** `npm run lint` y `npm run build` del frontend aprobados; la restauración de dependencias .NET, incluida Stripe.net, aprobó.
- **Estado:** abierto.

## Bugs corregidos

### El frontend operaba con datos en memoria y permitía entrar al panel sin autenticación

- **Identificador:** BUG-2026-001
- **Fecha:** 2026-11-27
- **Entorno afectado:** `frontend-riku/` y la integración con `backend-riku/`.
- **Síntoma:** catálogo, carrito, reservas, perfil y operaciones administrativas se resolvían en el navegador y se perdían al recargar. Los atajos de demostración permitían seleccionar el rol Administrador sin autenticar una cuenta en la API.
- **Causa raíz:** `useRikuStore` mantenía todos los datos en estado local y `AuthView` asignaba el rol seleccionado sin llamar a los endpoints de identidad.
- **Solución:** se agregó un cliente HTTP para la API, manejo del JWT en `sessionStorage`, registro e inicio de sesión reales, rutas privadas por sesión y rol, carga del catálogo y sesiones desde SQL Server, perfil, reservas, pago simulado, boletos y operaciones administrativas disponibles en el backend. Vite reenvía `/api` a ASP.NET Core durante el desarrollo.
- **Verificación:** 39 pruebas unitarias y 15 de integración aprobadas; `npm run lint`, `npm run build` y `dotnet format --verify-no-changes` aprobados. El healthcheck devolvió `ok`, el proxy de Vite obtuvo 8 museos y el login de administrador accedió al endpoint protegido.
- **Estado:** corregido.

### El carrito no actualizaba correctamente la cantidad por tipo de entrada

- **Identificador:** BUG-2026-002
- **Fecha:** 2026-11-27
- **Entorno afectado:** `frontend-riku/src/features/reservations/ReservationViews.tsx`.
- **Síntoma:** los botones para aumentar o reducir entradas enviaban el identificador de la sesión. Cuando había más de un tipo de entrada para la misma sesión, el estado del carrito no encontraba el artículo exacto para actualizarlo.
- **Causa raíz:** el estado identifica cada artículo mediante la clave compuesta `sessionId-ticketCategory`, pero la vista utilizaba únicamente `sessionId`.
- **Solución:** la vista usa ahora la clave única del artículo para sus acciones y para la clave de React. La actualización o eliminación de una línea del carrito afecta únicamente al tipo de entrada elegido.
- **Verificación:** `npm run lint`, `npm run build` y revisión estática de las referencias a datos de demostración.
- **Estado:** corregido.

### Eliminar un usuario solo lo desactivaba y el aviso podía sobrevivir al cierre de sesión

- **Identificador:** BUG-2026-003
- **Fecha:** 2026-11-27
- **Entorno afectado:** administración de `frontend-riku/` e identidad de `backend-riku/`.
- **Síntoma:** el botón Eliminar cambiaba el estado de la cuenta en vez de retirarla de la base de datos. Además, una notificación de administración podía continuar visible después de cerrar sesión y llegar a la pantalla de acceso.
- **Causa raíz:** el caso de uso del backend aplicaba una desactivación lógica; el estado del aviso del frontend no se limpiaba al terminar la sesión ni estaba limitado a una sesión autenticada.
- **Solución:** el endpoint administrativo elimina físicamente usuarios que no tienen reservas ni validaciones; cuando existe historial operativo devuelve conflicto para proteger las relaciones. El frontend limpia los avisos al cerrar sesión, los muestra solo mientras existe un perfil autenticado y emite confirmaciones de guardado o eliminación en cada módulo administrativo.
- **Verificación:** prueba de integración existente para el borrado de usuario, compilación .NET, lint y build del frontend, y prueba HTTP contra SQL Server: crear usuario temporal, eliminarlo y confirmar `204 No Content` seguido de `404 Not Found`.
- **Estado:** corregido.

### El modal administrativo transparentaba la tarjeta en lugar del contenido posterior

- **Identificador:** BUG-2026-004
- **Fecha:** 2026-11-28
- **Entorno afectado:** `frontend-riku/src/features/administration/`.
- **Síntoma:** al editar una entidad, el formulario se veía traslúcido; el contenido que debía quedar visible de forma atenuada detrás del modal no tenía una separación visual clara.
- **Causa raíz:** el mismo estilo de opacidad se aplicaba a la tarjeta del formulario y al overlay construido manualmente.
- **Solución:** se centralizó el comportamiento en `ModalDialog`, usando el elemento nativo `dialog`. La tarjeta ahora tiene fondo blanco opaco y el `::backdrop` aplica la transparencia y desenfoque exclusivamente a la pantalla posterior.
- **Verificación:** lint y build de React aprobados; el modal conserva cierre visible, `Esc`, retorno de foco y descarte al pulsar fuera cuando el navegador lo admite.
- **Estado:** corregido.

### La información de creación de una reserva se reemplazaba por la fecha del navegador

- **Identificador:** BUG-2026-005
- **Fecha:** 2026-11-28
- **Entorno afectado:** `frontend-riku/src/hooks/useRikuStore.ts`.
- **Síntoma:** el frontend asignaba la fecha actual del navegador a `createdAt` al transformar una reserva, aunque la API ya devolvía la fecha real almacenada.
- **Causa raíz:** el contrato TypeScript de `ReservationDto` omitía `createdAt` y el adaptador usaba `new Date()` como sustituto.
- **Solución:** el contrato incluye `createdAt` y el adaptador usa el valor devuelto por ASP.NET Core. Los datos operativos mostrados por el panel provienen de la API.
- **Verificación:** revisión de las consultas administrativas, lint y build del frontend.
- **Estado:** corregido.
# Bugs corregidos

### El panel administrativo quedaba en blanco al recibir una métrica nueva

- **Identificador:** BUG-2026-006
- **Fecha:** 2026-11-28
- **Entorno afectado:** `frontend-riku/src/features/administration/AdminAnalytics.tsx`.
- **Síntoma:** al abrir `/admin`, el panel no mostraba contenido cuando una métrica no tenía periodo anterior comparable.
- **Causa raíz:** la API omite `changePercentage` al serializar el valor `null`; el componente intentaba ejecutar `toLocaleString()` sobre `undefined`.
- **Solución:** la vista trata `null` y `undefined` como el estado `Nuevo`, sin ejecutar formato numérico.
- **Verificación:** recarga de `/admin`, ESLint y build de producción de Vite.
- **Estado:** corregido.

