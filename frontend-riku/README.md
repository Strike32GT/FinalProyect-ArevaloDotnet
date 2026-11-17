# Frontend de Riku

Interfaz web de Riku creada con React, TypeScript, Vite, React Router y Tailwind CSS v4. Esta etapa cubre un frontend funcional con datos de muestra: no consume una API ni persiste información fuera de la sesión del navegador.

## Experiencia actual

- Catálogo de museos con búsqueda, filtros, detalle, sesiones y selección de entradas.
- Carrito, checkout y pago simulado que crean reservas y boletos en memoria.
- Área de visitante: cuenta, reservas y entradas digitales.
- Área administrativa: panel, CRUD de museos, sesiones y usuarios; gestión de reservas y validación de boletos.
- Entornos de navegación separados: el visitante explora, consulta museos y noticias; el administrador opera el panel CRUD.
- Carrito lateral reutilizable que se habilita al agregar entradas; soporta fechas agotadas y entradas de adulto, niño y adulto mayor.
- Alertas temporales para confirmar acciones como agregar entradas, finalizar compras y cerrar sesión.
- Inicio de visitante con cartas visuales locales y una sección familiar con imagen editorial generada para el proyecto.
- Acceso inicial por `/login`, registro por `/registro` y atajos temporales para las vistas de visitante y administrador.
- Carrusel automático con las imágenes de `src/assets/` y una introducción con efecto de máquina de escribir.
- Paginación en catálogo, reservas, entradas y tablas administrativas; cada vista renderiza solo su página local.
- Navegación responsive, datos simulados de Lima y estados visuales para cada operación.

## Estructura por funcionalidades

```text
src/
├── components/          # Layout y componentes UI reutilizables
├── data/                # Datos simulados iniciales
├── features/
│   ├── account/         # Perfil del visitante
│   ├── administration/  # Panel y CRUD administrativo
│   ├── catalog/         # Exploración, detalle y sesiones
│   └── reservations/    # Carrito, checkout, reservas y entradas
├── hooks/               # Estado en memoria de la demo
└── types.ts             # Contratos de la UI
```

El hook `useRikuStore` simula el futuro cliente de API. Los cambios se reinician al recargar; precios, cupos, autorización y pagos reales se resolverán en el backend ASP.NET Core.

## Rutas principales

| Ruta | Vista |
|---|---|
| `/login` | Inicio de sesión y accesos de demostración. |
| `/registro` | Creación simulada de cuenta. |
| `/inicio` | Catálogo paginado de museos. |
| `/museos`, `/noticias` | Directorio filtrable y novedades culturales del visitante. |
| `/carrito`, `/checkout`, `/reservas`, `/entradas`, `/cuenta` | Flujo del visitante. |
| `/admin` | Resumen administrativo. |
| `/admin/museos`, `/admin/sesiones`, `/admin/reservas`, `/admin/entradas`, `/admin/usuarios` | Gestión administrativa paginada. |

La paginación actual limita el renderizado en cliente. Cuando la API exista, sus parámetros `page` y `pageSize` reemplazarán el arreglo completo simulado. El carrito usa estado temporal y no redirige al visitante al abrirse.

## Ejecutar

```powershell
npm ci
npm run dev
```

## Calidad

```powershell
npm run lint
npm run build
```

El logo de la interfaz vive en `src/assets/riku-logo-concept.png`.
