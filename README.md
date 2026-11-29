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

## Resumen de commits

| Fecha | Hash | Mensaje |
|---|---|---|
| 2026-09-26 | c6258e8 | agrega perfil proyectos y completa navegacion del prototipo |
| 2026-09-16 | ebe51c1 | Add Tatiana Solis to student list |
| 2026-09-16 | 85e128a | Agrega validacion al formulario de solicitud |
| 2026-09-16 | 61902eb | Agrega competencias dinamicas y validacion en publicar iniciativa |
| 2026-09-16 | 382e2b7 | Agrega renderizado dinamico del detalle con visibilidad y eliminacion |
| 2026-09-16 | 9bbc052 | Actualiza datos con visibilidad y descripcion, y enlaza detalle por id |
| 2026-09-10 | 52f0641 | Agrega carga de datos y renderizado dinamico del catalogo |
| 2026-09-10 | 2525473 | Crea el formulario de publicar iniciativa en Bootstrap |
| 2026-09-10 | ea99b7c | Convierte el detalle de iniciativa a Bootstrap |
| 2026-09-10 | 50f2b28 | Convierte el catalogo a Bootstrap |
| 2026-09-10 | 0510b6f | Renombra paginas para coincidir con los enlaces del catalogo |
| 2026-09-09 | 76a6366 | Agrega formulario de solicitud de participacion |
| 2026-09-08 | 25a4561 | Agrega página de detalle de iniciativa |
| 2026-09-07 | 6c74fe6 | Completar la estructura semantica del catalogo |
| 2026-09-07 | 160e80f | Agregar las tarjetas de resultados del catalogo |
| 2026-09-07 | 02a0108 | Agregar el main con h1 y el panel de filtros del catalogo |
| 2026-09-07 | adf0472 | Maquetar el encabezado y la navegacion del catalogo |
| 2026-09-06 | 49bc187 | Agregar tabla de resumen de commits al README |
| 2026-09-06 | 452e4db | Merge branch main of innovation-hub |
| 2026-09-06 | 086c9d0 | Crear estructura del avance 1 y documentacion inicial |
| 2026-09-06 | e002bac | Initialize README with project information |
| 2026-09-06 | 3900e20 | Delete README.md |
| 2026-09-06 | d21a70a | Initial commit |
