
# Innovation Hub

Proyecto del curso SOFT-12 — Programación Web Avanzada.

**Estudiantes:** Andreina Leal y Tatiana Solis  
**Sección:** SCV2  
**Periodo:** III cuatrimestre 2026  
**Docente:** Álvaro Cordero Peña  
**Universidad:** CENFOTEC

## Descripción del proyecto

Innovation Hub es una aplicación web para la comunidad universitaria que permite publicar ideas, necesidades y retos, identificar las competencias necesarias y formar equipos interdisciplinarios que posteriormente pueden convertirse en proyectos.

## Estado del proyecto

| Avance | Implementación | Carpeta |
|---|---|---|
| 1 | Prototipo HTML, Bootstrap y Sass | `avance1/` |
| 2 | React, Express y MongoDB | `cliente/`, `servidor/` |
| Tarea 3 | ASP.NET Core 10, Entity Framework Core y SQL Server | `servidor-net/` |
| Entrega final | React, ASP.NET Core 8, Entity Framework Core y SQLite | `cliente/`, `servidor-dotnet/` |


## CRUD escogidos para la entrega final

- **Categoría A (recursos principales):** Iniciativas.
- **Categoría B (recursos de interacción):** Solicitudes de participación.

El documento de respuestas está en [docs/respuestas.md](docs/respuestas.md).

## Arquitectura

React (Vite) → HTTP/JSON → ASP.NET Core Web API → Entity Framework Core → SQLite.

Los controladores gestionan las peticiones, permisos y reglas de negocio. AuthService gestiona la autenticación y AppDbContext el acceso a la base de datos relacional.

Las migraciones de Entity Framework Core permiten versionar y reconstruir el esquema de la base de datos.

El cliente consulta también la API pública de GitHub para mostrar información del repositorio asociado a un proyecto.

## Funcionalidades principales

- Registro e inicio de sesión de usuarios.
- Gestión del perfil personal.
- Consulta y búsqueda de usuarios por competencias.
- Publicación, consulta y edición de iniciativas.
- Catálogo de iniciativas con filtros.
- Gestión de competencias requeridas.
- Control de visibilidad de las iniciativas.
- Envío y gestión de solicitudes de participación.
- Conformación de equipos de trabajo.
- Conversión de iniciativas en proyectos.
- Consulta de proyectos.
- Integración con la API pública de GitHub.
- Persistencia de información mediante una base de datos relacional.

## Instalación y ejecución del avance final

### Requisitos

- SDK .NET 8 (8.0.428 según global.json).
- Node.js 18 o superior.
- npm.
- Git.

No se necesita instalar MongoDB ni SQL Server para ejecutar la implementación del avance final basada en SQLite.

### 1. Configuración y ejecución del backend

Desde la raíz del repositorio, abrir una terminal CMD y ejecutar:

```cmd
cd servidor-dotnet
dotnet restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=innovationhub.db"
set ASPNETCORE_ENVIRONMENT=Development
dotnet build
dotnet run --no-launch-profile -- --urls http://localhost:5000
```

La cadena de conexión se almacena mediante user-secrets, fuera del repositorio.

El entorno Development permite cargar automáticamente esta configuración local.

La base de datos SQLite `innovationhub.db` se crea y migra automáticamente al iniciar el servidor.

Para verificar el funcionamiento del backend, ingresar a:

http://localhost:5000/api/health

La respuesta esperada es:

```json
{
  "status": "ok",
  "application": "Innovation Hub"
}
```

La documentación interactiva de Swagger está disponible en el entorno de desarrollo:

http://localhost:5000/swagger

### 2. Configuración y ejecución del frontend

Abrir una segunda terminal CMD desde la raíz del repositorio:

```cmd
cd cliente
npm.cmd install
notepad .env
```

Guardar el siguiente contenido en el archivo `.env`:

```dotenv
VITE_API_URL=http://localhost:5000/api
VITE_GITHUB_API_URL=https://api.github.com
```

Ejecutar:

```cmd
npm.cmd run dev
```

Ingresar desde el navegador a:

http://localhost:5173

Mantener ambas terminales abiertas durante la ejecución del sistema.

La configuración CORS del backend permite las solicitudes provenientes de este origen.

### 3. Compilación del frontend

Para generar los archivos de producción:

```cmd
cd cliente
npm.cmd run build
```

Los archivos generados se almacenan en `cliente/dist/`.

Esta carpeta se encuentra excluida del control de versiones.

## Base de datos

La implementación del avance final utiliza SQLite como motor de base de datos relacional y Entity Framework Core como herramienta de acceso a datos.

El modelo incluye las siguientes entidades:

- User
- Skill
- UserSkill
- Initiative
- InitiativeSkill
- TeamMember
- Request
- Project
- Session

Las relaciones, restricciones e índices se configuran mediante AppDbContext y las migraciones de Entity Framework Core.

No se migraron los datos históricos de MongoDB. Para probar el avance final se pueden registrar nuevos usuarios desde la aplicación.

No es necesario ejecutar el seed del avance 2.

## Seguridad y persistencia

La aplicación incorpora los siguientes mecanismos:

- Contraseñas protegidas mediante PasswordHasher de ASP.NET Core.
- Tokens de sesión opacos almacenados como hashes SHA-256.
- Expiración de sesiones.
- Revocación de sesiones al cerrar sesión.
- Validación de permisos en las operaciones del backend.
- Validación de datos de entrada.
- Identificadores mediante cadenas UUID.
- Configuración externa de la cadena de conexión mediante user-secrets.
- Restricción de orígenes mediante CORS.

Los archivos `.env`, las bases de datos locales, las dependencias instaladas y los resultados de compilación no deben almacenarse en el repositorio.

## Pruebas funcionales

Durante el desarrollo y la integración del avance final se realizaron pruebas manuales de las siguientes funcionalidades:

| Prueba | Resultado |
|---|---|
| Compilación del backend | Satisfactoria |
| Generación del frontend de producción | Satisfactoria |
| Inicio del servidor ASP.NET Core | Satisfactoria |
| Aplicación de migraciones | Satisfactoria |
| Conexión con SQLite | Satisfactoria |
| Registro de usuarios | Satisfactoria |
| Inicio de sesión | Satisfactoria |
| Cierre de sesión | Satisfactoria |
| Consulta del catálogo | Satisfactoria |
| Creación de iniciativas | Satisfactoria |
| Edición de iniciativas | Satisfactoria |
| Gestión de competencias | Satisfactoria |
| Envío de solicitudes | Satisfactoria |
| Consulta de solicitudes | Satisfactoria |
| Aceptación de solicitudes | Satisfactoria |
| Incorporación de miembros al equipo | Satisfactoria |
| Conversión de iniciativas en proyectos | Satisfactoria |
| Consulta de proyectos | Satisfactoria |
| Integración con GitHub | Satisfactoria |
| Actualización del perfil | Satisfactoria |
| Búsqueda de usuarios por competencias | Satisfactoria |
| Configuración externa de la conexión | Satisfactoria |
| Integración de los formularios actualizados | Satisfactoria |

Estos resultados corresponden a pruebas manuales realizadas durante el desarrollo y la integración. No representan una certificación exhaustiva de todos los requisitos ni de todos los casos del contrato de la API.

## Limitaciones y consideraciones

- La implementación del avance final utiliza SQLite como motor relacional.
- La auditoría de npm detectó cuatro vulnerabilidades en las dependencias del frontend: tres moderadas y una alta.
- Las correcciones propuestas por npm requieren actualizaciones mayores de Vite y React Router, por lo que deben evaluarse y probarse antes de aplicarlas.
- Se recomienda utilizar el sistema en localhost mientras se resuelven las vulnerabilidades identificadas.
- Las pruebas funcionales principales fueron satisfactorias. La validación exhaustiva del contrato de la API permanece pendiente.
- La implementación de SQL Server correspondiente a la Tarea 3 se conserva como evidencia histórica del trabajo realizado.
- Los datos de prueba locales no se incluyen en el repositorio.
- La validación definitiva de los requisitos queda sujeta a la rúbrica oficial de la entrega final.

## Documentación y pruebas

- [Contrato original de la API](docs/api-contract.md).
- [Modelo de datos histórico](docs/modelo-datos.md).
- [Modelo relacional del avance final](docs/modelo-relacional.md).
- [Pruebas y revisión de compatibilidad](docs/pruebas-avance-final.md).
- [Investigación sobre Entity Framework Core](docs/investigacion-efcore.md).
- [Colección Postman del avance 2](pruebas/innovation-hub.postman_collection.json).
- [Resultados históricos de Newman](pruebas/resultado-newman.txt).

La colección Postman y los resultados de Newman correspondientes al avance 2 se conservan como referencia histórica. La colección depende de datos de siembra de MongoDB y no constituye una prueba aprobada de la implementación del avance final.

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

## Anexo histórico — Servidor .NET de la Tarea 3

La carpeta `servidor-net/` contiene la implementación desarrollada para la Tarea 3 utilizando SQL Server y Entity Framework Core 10.

Esta implementación se conserva como evidencia del trabajo anterior, incluyendo el modelo relacional, las migraciones, los datos de siembra, las consultas SQL y las rutas de lectura.

Para ejecutar la implementación actual de la entrega final se debe utilizar `servidor-dotnet/` junto con `cliente/`.

### Requisitos de la implementación histórica

- SDK .NET 10.0.404.
- SQL Server (LocalDB, Express o contenedor).
- Herramienta de Entity Framework Core.

### Configuración de la cadena de conexión

La cadena de conexión no se encuentra almacenada en el repositorio. Se configura mediante user-secrets bajo la clave `ConnectionStrings:InnovationHub`.

```cmd
cd servidor-net
dotnet user-secrets set "ConnectionStrings:InnovationHub" "<su cadena de conexion a SQL Server>"
```

### Migraciones

Desde la carpeta `servidor-net/`:

```cmd
dotnet ef database update
```

Las migraciones `Inicial`, `SolicitudesYProyectos` y `DatosDeSiembra` crean las tablas y cargan los datos de prueba.

Para reconstruir completamente una base de datos de prueba se puede utilizar `dotnet ef database drop --force` antes de aplicar las migraciones.

Advertencia: este comando elimina la base de datos configurada y sus registros. No debe utilizarse sobre una base de datos con información que se necesite conservar.

### Ejecución de la implementación histórica

```cmd
dotnet run --launch-profile http
```

Dirección:

http://localhost:5257

Las peticiones de prueba se encuentran en `servidor-net/requests.http`.

Las consultas SQL comentadas se encuentran en `servidor-net/sql/consultas.sql`.

El modelo relacional histórico se encuentra documentado en `docs/modelo-datos.md`.

## Repositorio

https://github.com/AndreinaLeal/innovation-hub

Proyecto académico desarrollado para el curso SOFT-12 — Programación Web Avanzada de la Universidad CENFOTEC.
