# Frontend de Riku

Interfaz web de Riku creada con React, TypeScript, Vite, React Router y Tailwind CSS v4. Esta etapa cubre un frontend funcional con datos de muestra: no consume una API ni persiste información fuera de la sesión del navegador.

## Experiencia actual

- Inicio editorial con ocho cartas visuales locales, selección directa de museos y una experiencia familiar con dos escenas de museo.
- Catálogo de museos con búsqueda, filtros, detalle, sesiones y selección de entradas; incluye una oferta ampliada de museos nacionales y privados.
- Carrito, checkout y pago simulado que crean reservas y boletos en memoria.
- Área de visitante: cuenta con sidebar vertical, reservas, perfil editable y entradas digitales con tipo de entrada y descarga mediante PDF del navegador.
- Área administrativa: panel con transición por módulo, CRUD modal de museos, horarios y usuarios; reservas con cantidad, detalles de entradas y validación de códigos bajo demanda.
- Entornos de navegación separados: el visitante explora, consulta museos y noticias; el administrador opera el panel CRUD.
- Carrito lateral reutilizable que se habilita al agregar entradas; soporta fechas agotadas y entradas de adulto, niño y adulto mayor.
- Alertas temporales para confirmar acciones como agregar entradas, finalizar compras y cerrar sesión.
- Inicio de visitante sin filtros: prioriza el contenido cultural y anima sus titulares principales; los controles de búsqueda y tipo quedan exclusivamente en `/museos`.
- Acceso inicial y registro optimizados para caber a escala normal de pantalla, con mensajes distintos para viaje/cultura y cultura/aprendizaje.
- Las acciones de crear o editar se resuelven en tarjetas emergentes; eliminar siempre solicita confirmación.
- Carrusel automático con las imágenes de `src/assets/` y una introducción con efecto de máquina de escribir.
- Paginación local: el directorio de museos muestra seis elementos por página; reservas, entradas y tablas administrativas conservan su propia paginación.
- Navegación responsive: el visitante no muestra un acceso de demostración al panel, y el administrador utiliza una barra limpia con acceso de perfil.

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
| `/admin/museos`, `/admin/sesiones`, `/admin/reservas`, `/admin/usuarios` | Gestión administrativa paginada. La validación de entradas vive dentro de Reservas. |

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
