# Innovation Hub

Proyecto del curso SOFT-12 — Programación web avanzada.

**Estudiantes:** Andreina Leal y Tatiana Solis
**Sección:** SCV2 · **Periodo:** III cuatrimestre 2026
**Docente:** Álvaro Cordero Peña

Innovation Hub es una aplicación web para la comunidad universitaria: permite publicar ideas, necesidades y retos, identificar las competencias necesarias y formar equipos interdisciplinarios que luego pueden convertirse en proyectos.

## Estado del proyecto

| Avance | Implementación | Carpeta |
|---|---|---|
| 1 | Prototipo HTML, Bootstrap y Sass | `avance1/` |
| 2 | React, Express y MongoDB | `cliente/`, `servidor/` |
| 3 | React, ASP.NET Core 8, Entity Framework Core y SQLite | `cliente/`, `servidor-dotnet/` |

## Arquitectura

React (Vite) → HTTP/JSON → ASP.NET Core Web API → EF Core → SQLite.

Los controladores gestionan las peticiones, permisos y reglas de negocio; AuthService gestiona la autenticación y AppDbContext el acceso relacional. Las migraciones versionan el esquema. El cliente consulta también la API pública de GitHub para mostrar información del repositorio de un proyecto.

## Instalación y ejecución del avance final

Requisitos: SDK .NET 8 (8.0.428 según global.json), Node.js 18 o superior y npm. No se necesita instalar MongoDB para este avance.

Desde la raíz del repositorio, en una terminal CMD:

```cmd
cd servidor-dotnet
dotnet restore
dotnet build
dotnet run --no-launch-profile -- --urls http://localhost:5000
```

La base SQLite `innovationhub.db` se crea y migra automáticamente al iniciar. Verificar `http://localhost:5000/api/health`.

En otra terminal, desde la raíz:

```cmd
cd cliente
npm.cmd install
notepad .env
```

Guardar en `.env`:

```dotenv
VITE_API_URL=http://localhost:5000/api
VITE_GITHUB_API_URL=https://api.github.com
```

```cmd
npm.cmd run dev
```

Abrir `http://localhost:5173`. Mantener ambas terminales abiertas. CORS admite ese origen. Registrar dos usuarios nuevos para probar la creación de iniciativas, solicitudes y proyectos. No se migraron los datos históricos de MongoDB ni se requiere ejecutar el seed del avance 2.

## Seguridad y persistencia

Contraseñas protegidas mediante PasswordHasher de ASP.NET Core; tokens opacos almacenados como hashes SHA-256, con expiración y revocación al cerrar sesión. Los identificadores son cadenas UUID. No versionar archivos `.env`, bases locales ni resultados de compilación.

## Documentación y pruebas

- [Contrato original congelado](docs/api-contract.md).
- [Modelo de datos histórico](docs/modelo-datos.md).
- [Modelo relacional del avance final](docs/modelo-relacional.md).
- [Pruebas y revisión de compatibilidad](docs/pruebas-avance-final.md).
- La colección Postman del avance 2 se conserva como referencia histórica; depende de datos seed de MongoDB y no constituye una prueba aprobada del avance final.

## Resumen de commits del Avance 1

Tabla verificada contra el historial real hasta la etiqueta `entrega-1` (25 commits en 8 días distintos: 6, 7, 8, 9, 10, 16, 26 y 27 de setiembre de 2026).

| N.º | Fecha | Commit | Mensaje | Sección del sistema | Cambio principal |
|---:|---|---|---|---|---|
| 1 | 2026-09-06 | `d21a70a` | Initial commit | Repositorio | Crea el repositorio con un README inicial. |
| 2 | 2026-09-06 | `3900e20` | Delete README.md | Documentación | Elimina el README inicial para rehacerlo. |
| 3 | 2026-09-06 | `e002bac` | Initialize README with project information | Documentación | Agrega al README los datos del proyecto. |
| 4 | 2026-09-06 | `086c9d0` | Crear estructura del avance 1 y documentacion inicial | Estructura del proyecto | Crea .gitignore, carpetas de avance1, JSON de datos, index.html, app.js y las primeras variables de Sass. |
| 5 | 2026-09-06 | `452e4db` | Merge branch 'main' of innovation-hub | Repositorio | Une la rama main remota con el trabajo local. |
| 6 | 2026-09-06 | `49bc187` | Agregar tabla de resumen de commits al README | Documentación | Agrega al README la tabla de resumen de commits. |
| 7 | 2026-09-07 | `adf0472` | Maquetar el encabezado y la navegacion del catalogo | Catálogo | Maqueta el encabezado y la navegación de catalogo.html. |
| 8 | 2026-09-07 | `02a0108` | Agregar el main con h1 y el panel de filtros del catalogo | Catálogo | Agrega el contenido principal con h1 y el panel de filtros. |
| 9 | 2026-09-07 | `160e80f` | Agregar las tarjetas de resultados del catalogo | Catálogo | Agrega las tarjetas de resultados. |
| 10 | 2026-09-07 | `6c74fe6` | Completar la estructura semantica del catalogo | Catálogo | Completa la estructura semántica de la página. |
| 11 | 2026-09-08 | `25a4561` | Agrega pagina de detalle de iniciativa | Detalle de iniciativa | Crea la página de detalle con sus estilos. |
| 12 | 2026-09-09 | `76a6366` | Agrega formulario de solicitud de participacion | Solicitud de participación | Crea el formulario de solicitud y sus estilos. |
| 13 | 2026-09-10 | `0510b6f` | Renombra paginas para coincidir con los enlaces del catalogo | Estructura y Sass | Renombra detalle.html y solicitudes.html, y agrega styles.scss y package.json. |
| 14 | 2026-09-10 | `50f2b28` | Convierte el catalogo a Bootstrap | Catálogo | Migra el catálogo a la grilla y los componentes de Bootstrap. |
| 15 | 2026-09-10 | `ea99b7c` | Convierte el detalle de iniciativa a Bootstrap | Detalle de iniciativa | Migra el detalle a Bootstrap. |
| 16 | 2026-09-10 | `2525473` | Crea el formulario de publicar iniciativa en Bootstrap | Registro de iniciativa | Crea publicar.html con el formulario en Bootstrap. |
| 17 | 2026-09-10 | `52f0641` | Agrega carga de datos y renderizado dinamico del catalogo | Catálogo | Carga las iniciativas desde JSON y genera las tarjetas con JavaScript. |
| 18 | 2026-09-16 | `9bbc052` | Actualiza datos con visibilidad y descripcion, y enlaza detalle por id | Datos y catálogo | Agrega visibilidad y descripción a los datos y enlaza cada tarjeta al detalle por id. |
| 19 | 2026-09-16 | `382e2b7` | Agrega renderizado dinamico del detalle con visibilidad y eliminacion | Detalle de iniciativa | Genera el detalle desde los datos, aplica la visibilidad y agrega la eliminación. |
| 20 | 2026-09-16 | `61902eb` | Agrega competencias dinamicas y validacion en publicar iniciativa | Registro de iniciativa | Agrega competencias dinámicas y validación con JavaScript. |
| 21 | 2026-09-16 | `85e128a` | Agrega validacion al formulario de solicitud | Solicitud de participación | Valida el formulario de solicitud con mensajes por campo. |
| 22 | 2026-09-16 | `ebe51c1` | Add Tatiana Solis to student list | Documentación | Agrega a Tatiana Solís a la lista de integrantes del README. |
| 23 | 2026-09-26 | `c6258e8` | agrega perfil proyectos y completa navegacion del prototipo | Perfil, proyectos e inicio | Agrega las páginas de perfil y proyectos, el CSS de inicio, las categorías en JSON y completa la navegación. |
| 24 | 2026-09-26 | `ff2f78d` | actualiza documentacion del avance 1 | Documentación | Actualiza el README del avance 1. |
| 25 | 2026-09-27 | `64cc60f` | Corrige categorias, agrega persistencia real a publicar/editar y segundo parcial de Sass | Iniciativas y Sass | Corrige categorías, guarda y edita iniciativas en localStorage y agrega el parcial _componentes.scss. |



## Servidor .NET (servidor-net) — Tarea 3

Primer paso del servidor de la entrega final: el modelo del Innovation Hub en SQL Server con Entity Framework Core 10. Aún no es la API completa: incluye el modelo, las migraciones, los datos de siembra y dos rutas de lectura (`GET /api/initiatives` y `GET /api/initiatives/{id}/members`).

### Requisitos

- .NET SDK 10.0.404 (lo fija `servidor-net/global.json`)
- SQL Server (LocalDB, Express o contenedor)
- Herramienta de EF Core: `dotnet tool install --global dotnet-ef`

### Configurar el secreto de la cadena de conexión

La cadena de conexión **no** está en el repositorio. Se guarda con user-secrets bajo la clave `ConnectionStrings:InnovationHub`:

```bash
cd servidor-net
dotnet user-secrets set "ConnectionStrings:InnovationHub" "<su cadena de conexion a SQL Server>"
```

### Reconstruir la base con las migraciones

```bash
cd servidor-net
dotnet ef database drop --force
dotnet ef database update
```

Las migraciones (`Inicial`, `SolicitudesYProyectos`, `DatosDeSiembra`) crean las tablas y cargan los datos de prueba.

### Ejecutar y probar

```bash
dotnet run --launch-profile http     # http://localhost:5257
```

Las peticiones de prueba están en `servidor-net/requests.http` y las consultas SQL comentadas en `servidor-net/sql/consultas.sql`.
El modelo relacional está documentado en `docs/modelo-datos.md`.
