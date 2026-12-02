# Innovation Hub — Documento de respuestas

**Universidad CENFOTEC** · SOFT-12 Programación Web Avanzada · Sección SCV2 · III cuatrimestre 2026  
Docente: Álvaro Cordero Peña  
Estudiantes: Andreina Leal y Tatiana Solis

### Sobre el código que se cita

Todos los extractos de este documento salen del repositorio entregado. Para el servidor .NET se usa `servidor-dotnet/` (ASP.NET Core 8, Entity Framework Core y SQLite), que es la implementación indicada en el README como la de la entrega final; la carpeta `servidor-net/` (SQL Server) se conserva como la versión histórica de la Tarea 3. Para el servidor de JavaScript se usa `servidor/` (Express y MongoDB). El CRUD de la categoría B que se explica es Solicitudes de participación, y el de la categoría A es Iniciativas. Las respuestas siguen el flujo de Solicitudes, que está organizado en controlador, servicio (`RequestService`), DTOs y DbContext.

Los extractos de SQL de la pregunta 2 no están escritos a mano: son las consultas que Entity Framework Core registró en la terminal del servidor al usar la aplicación desde el cliente React, con dos usuarios de prueba.

## Pregunta 1. Arquitectura

Seguimos una petición real: una persona solicita participar en una iniciativa con POST /api/initiatives/{initiativeId}/requests y un cuerpo JSON con message, mainSkill, desiredRole y availability. Las piezas participan en este orden.

### 1. Configuración de arranque: CORS, servicios y base de datos

**Archivo:** `servidor-dotnet/Program.cs`

```csharp
builder.Services.AddControllers();
builder.Services.AddScoped<InnovationHub.Api.Services.AuthService>();
builder.Services.AddScoped<InnovationHub.Api.Services.RequestService>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

policy.WithOrigins("http://localhost:5173")
      .AllowAnyHeader()
      .AllowAnyMethod();
// ...
app.UseCors("ReactClient");
app.MapControllers();
```

Program.cs registra los controladores, el AuthService, el RequestService y el AppDbContext en el contenedor de inyección de dependencias, y deja abierto CORS solo para el origen del cliente React (localhost:5173). La cadena de conexión no está en el código: se lee con GetConnectionString y se guarda en User Secrets. MapControllers conecta cada atributo de ruta con su método.

### 2. El DTO de entrada

**Archivo:** `servidor-dotnet/DTOs/RequestDtos.cs`

```csharp
public record RequestDto(
    string? Message,
    string? MainSkill,
    string? DesiredRole,
    string? Availability
);
```

Cuando llega la petición, ASP.NET convierte el JSON del cuerpo en este record (model binding). El DTO describe únicamente lo que el cliente tiene permiso de enviar.

### 3. El controlador: identifica a la persona y traduce el resultado

**Archivo:** `servidor-dotnet/Controllers/RequestsController.cs`

```csharp
public RequestsController(RequestService requests, AuthService auth)
{
    _requests = requests;
    _auth = auth;
}
// ...
private IActionResult ToResponse<T>(ServiceResult<T> result)
{
    return result.Ok
        ? StatusCode(result.Status, result.Data)
        : ApiError(result.Status, result.Code!, result.Message!);
}
// ...
[HttpPost("initiatives/{initiativeId}/requests")]
public async Task<IActionResult> Create(
    string initiativeId, RequestDto dto)
{
    var user = await CurrentUser();
    if (user == null) return Unauthorized401();

    return ToResponse(
        await _requests.CreateAsync(initiativeId, dto, user));
}
```

El controlador recibe los servicios por el constructor y no usa el DbContext. Su trabajo tiene tres pasos: (1) CurrentUser lee el encabezado Authorization: Bearer y llama a AuthService.Authenticate, que busca la sesión por el hash SHA-256 del token; si no hay sesión válida responde 401. (2) Llama a RequestService.CreateAsync con el DTO y el usuario. (3) ToResponse traduce el ServiceResult que devuelve el servicio: si salió bien, usa el código y los datos del resultado (201 con el DTO de salida); si falló, arma el error con el formato del contrato (error.code, error.message, error.details) que construye ApiError.

### 4. El servicio: valida, aplica las reglas y usa EF

**Archivo:** `servidor-dotnet/Services/RequestService.cs (método CreateAsync)`

```csharp
public async Task<ServiceResult<RequestResponseDto>> CreateAsync(
    string initiativeId, RequestDto dto, User user)
{
    if (!Valid(dto))
        return Fail<RequestResponseDto>(400, "VALIDATION_ERROR",
            "Revisa los datos de la solicitud.");

    await using var transaction =
        await _db.Database.BeginTransactionAsync();

    var initiative = await _db.Initiatives.FindAsync(initiativeId);

    if (initiative == null)
        return Fail<RequestResponseDto>(404, "NOT_FOUND",
            "La iniciativa no existe.");
    // ...
    if (initiative.Archived || initiative.Status == "completada")
        return Fail<RequestResponseDto>(409, "INITIATIVE_CLOSED",
            "La iniciativa no recibe solicitudes.");

    if (initiative.OwnerId == user.Id)
        return Fail<RequestResponseDto>(409, "OWN_INITIATIVE",
            "No puedes solicitar tu propia iniciativa.");
    // ... ALREADY_MEMBER y DUPLICATE_REQUEST con AnyAsync
```

El servicio concentra las reglas del dominio. Primero valida el DTO (mensaje de 20 a 600 caracteres, disponibilidad alta, media o baja, etc.). Luego abre una transacción, carga la iniciativa con FindAsync y aplica las reglas en orden; cada incumplimiento devuelve un ServiceResult de error con su código de estado (404 si no existe o es privada para esa persona, 409 si está cerrada, si es la propia iniciativa, si ya es miembro o si ya hay una pendiente). El servicio no sabe nada de HTTP: devuelve un código y un mensaje.

### 5. La entidad y el DbContext: guardar

```csharp
var request = new Req
{
    InitiativeId = initiativeId,
    ApplicantId = user.Id,
    Initiative = initiative,
    Applicant = user,
    Status = "pendiente"
};

Apply(request, dto);

_db.Requests.Add(request);
await _db.SaveChangesAsync();
await transaction.CommitAsync();

return ServiceResult<RequestResponseDto>.Success(Map(request), 201);
```

El estado (pendiente) y el solicitante (ApplicantId) no vienen del cliente: los pone el servidor a partir del token. Apply copia los cuatro campos del DTO a la entidad Request (modelo de la tabla Requests). _db.Requests.Add marca la entidad como nueva y SaveChangesAsync ejecuta el INSERT. Si el índice único filtrado detecta una solicitud pendiente duplicada (error 2067 de SQLite), un catch lo traduce a 409 DUPLICATE_REQUEST. Después se confirma la transacción y Map convierte la entidad en el DTO de salida, que el controlador envía con código 201.

### Cómo está repartida la responsabilidad

- **Program.cs: **configura servicios, base de datos y CORS.

- **RequestDto: **define qué datos entran.

- **RequestsController: **identifica a la persona, llama al servicio y traduce el resultado a código HTTP.

- **RequestService: **valida, aplica las reglas de negocio y opera con EF.

- **Request y AppDbContext: **representan la tabla Requests y la guardan.

- **RequestResponseDto: **define qué datos salen.

El orden de una petición es: CORS y enrutamiento (Program.cs) → model binding al RequestDto → controlador (autenticación) → servicio (validación, reglas, EF) → base de datos → servicio (conversión a DTO de salida) → controlador (código de estado) → respuesta JSON.

## Pregunta 2. Entity Framework

### La relación en la base

Una solicitud pertenece a una iniciativa y a un usuario (el solicitante). Eso es una llave foránea doble en la tabla Requests, creada por la migración InitialCreate.

**Archivo:** `servidor-dotnet/Migrations/20261125185252_InitialCreate.cs`

```csharp
table.PrimaryKey("PK_Requests", x => x.Id);
table.ForeignKey(
    name: "FK_Requests_Initiatives_InitiativeId",
    column: x => x.InitiativeId,
    principalTable: "Initiatives",
    principalColumn: "Id",
    onDelete: ReferentialAction.Restrict);
table.ForeignKey(
    name: "FK_Requests_Users_ApplicantId",
    column: x => x.ApplicantId,
    principalTable: "Users",
    principalColumn: "Id",
    onDelete: ReferentialAction.Restrict);
```

También hay una relación muchos a muchos resuelta con tabla intermedia: Initiatives y Skills mediante InitiativeSkills, con llave primaria compuesta (InitiativeId, SkillId). TeamMembers funciona igual entre Initiatives y Users, pero además guarda columnas propias (Role, JoinedAt).

### Cómo la representan las entidades y el DbContext

**Archivo:** `servidor-dotnet/Models/Request.cs`

```csharp
public string InitiativeId { get; set; } = "";
public string ApplicantId { get; set; } = "";

public Initiative Initiative { get; set; } = null!;
public User Applicant { get; set; } = null!;
```

**Archivo:** `servidor-dotnet/Data/AppDbContext.cs`

```csharp
public DbSet<Request> Requests => Set<Request>();
// ...
modelBuilder.Entity<TeamMember>()
    .HasKey(x => new { x.InitiativeId, x.UserId });

modelBuilder.Entity<Request>()
    .HasIndex(x => new { x.InitiativeId, x.ApplicantId })
    .IsUnique()
    .HasFilter("\"Status\" = 'pendiente'");
// ...
relationship.DeleteBehavior = DeleteBehavior.Restrict;
```

Cada tabla tiene su entidad y su DbSet. InitiativeId es la llave foránea (la columna) e Initiative es la navegación (el objeto relacionado); EF las empareja por convención de nombres. Para las tablas intermedias, HasKey declara la llave compuesta. El índice único filtrado hace que una persona solo tenga una solicitud pendiente por iniciativa, y el bucle final pone DeleteBehavior.Restrict en todas las llaves foráneas para que no se borren datos en cascada.

### Una consulta con EF que usa la relación

**Archivo:** `servidor-dotnet/Services/RequestService.cs`

```csharp
private static readonly Expression<Func<Req, RequestResponseDto>> ToDto =
    r => new RequestResponseDto(
        r.Id,
        new InitiativeRefDto(r.InitiativeId, r.Initiative.Title),
        new ApplicantRefDto(
            r.ApplicantId, r.Applicant.Name, r.Applicant.Career),
        r.Message, r.MainSkill, r.DesiredRole, r.Availability,
        r.Status, r.CreatedAt, r.UpdatedAt, r.ResolvedAt);
// ...
public async Task<ServiceResult<RequestResponseDto>> GetAsync(
    string id, User user)
{
    var dto = await _db.Requests.AsNoTracking()
        .Where(r => r.Id == id &&
            (r.ApplicantId == user.Id ||
             r.Initiative.OwnerId == user.Id))
        .Select(ToDto)
        .FirstOrDefaultAsync();
    // ...
}
```

La consulta usa las dos relaciones (r.Initiative.Title y r.Applicant.Name) sin escribir ningún JOIN: EF los deduce de las propiedades de navegación. Hasta antes de FirstOrDefaultAsync solo se está construyendo la consulta (ejecución diferida); la base se consulta en el momento en que se hace await de FirstOrDefaultAsync. Este es el SQL que EF registró en la terminal al abrir el detalle de una solicitud:

```sql
SELECT "r"."Id", "r"."InitiativeId", "i"."Title", "r"."ApplicantId",
       "u"."Name", "u"."Career", "r"."Message", "r"."MainSkill",
       "r"."DesiredRole", "r"."Availability", "r"."Status",
       "r"."CreatedAt", "r"."UpdatedAt", "r"."ResolvedAt"
FROM "Requests" AS "r"
INNER JOIN "Initiatives" AS "i" ON "r"."InitiativeId" = "i"."Id"
INNER JOIN "Users" AS "u" ON "r"."ApplicantId" = "u"."Id"
WHERE "r"."Id" = @__id_0
  AND ("r"."ApplicantId" = @__user_Id_1 OR "i"."OwnerId" = @__user_Id_1)
LIMIT 1
```

Se ve que: (1) los dos INNER JOIN salen de las llaves foráneas obligatorias; (2) el filtro de permisos (solo el solicitante o el dueño de la iniciativa) se traduce a WHERE y lo resuelve la base, no la memoria; (3) gracias a Select, solo se piden las columnas que necesita el DTO: no se trae el correo ni el hash de contraseña del usuario.

La paginación sigue el mismo principio. En el listado Mis solicitudes, OrderByDescending, Skip y Take están escritos antes de ToListAsync, y EF generó primero un conteo y luego la página con LIMIT y OFFSET dentro de una subconsulta:

```sql
SELECT COUNT(*)
FROM "Requests" AS "r"
WHERE "r"."ApplicantId" = @__user_Id_0;

SELECT "t"."Id", "t"."InitiativeId", "i"."Title", "t"."ApplicantId", "u"."Name", ...
FROM (
    SELECT "r"."Id", "r"."ApplicantId", ... "r"."UpdatedAt"
    FROM "Requests" AS "r"
    WHERE "r"."ApplicantId" = @__user_Id_0
    ORDER BY "r"."CreatedAt" DESC, "r"."Id"
    LIMIT @__p_2 OFFSET @__p_1
) AS "t"
INNER JOIN "Initiatives" AS "i" ON "t"."InitiativeId" = "i"."Id"
INNER JOIN "Users" AS "u" ON "t"."ApplicantId" = "u"."Id"
ORDER BY "t"."CreatedAt" DESC, "t"."Id"
```

El LIMIT/OFFSET va dentro de la subconsulta sobre Requests, antes de los JOIN, así que la base devuelve solo las filas de esa página. (En el SQL se abrevió con "..." la lista de columnas repetida.)

### Un método que modifica datos y cómo sabe EF qué guardar

**Archivo:** `servidor-dotnet/Services/RequestService.cs (método UpdateAsync)`

```csharp
var request = await TrackedQuery()
    .FirstOrDefaultAsync(r => r.Id == id);
// ... permisos, estado pendiente y validación ...
Apply(request, dto);

await _db.SaveChangesAsync();
await transaction.CommitAsync();
```

Primero se trae la solicitud con TrackedQuery() (que usa Include de Initiative y Applicant, porque hacen falta para revisar permisos). La entidad queda bajo seguimiento (change tracking): el DbContext guarda una copia de sus valores originales. Apply asigna Message, MainSkill, DesiredRole, Availability y UpdatedAt sobre el objeto. Al llamar a SaveChangesAsync, EF compara el estado actual contra esa copia y genera un UPDATE solo con lo que cambió. En la prueba se editó únicamente el mensaje, y esto fue lo que se ejecutó:

```sql
UPDATE "Requests" SET "Message" = @p0, "UpdatedAt" = @p1
WHERE "Id" = @p2
RETURNING 1;
```

Aunque Apply escribió los cinco campos, EF vio que MainSkill, DesiredRole y Availability tenían el mismo valor que antes y los dejó fuera. Si no hubiera cambiado nada, no enviaría ninguna sentencia. Con la misma lógica, al aceptar una solicitud (TransitionAsync) un solo SaveChangesAsync ejecutó tres sentencias en la misma transacción: un UPDATE de Initiatives (UpdatedAt), un UPDATE de Requests (ResolvedAt, Status, UpdatedAt) y un INSERT en TeamMembers para el nuevo miembro. Hay un costo que conviene reconocer: la consulta con Include del UpdateAsync trae todas las columnas de Request, Initiative y User, incluido el hash de contraseña, porque necesita entidades completas rastreadas; por eso las lecturas (Get, listados) usan Select a DTO y reservan el Include para las operaciones que modifican datos.

## Pregunta 3. DTO

### La entidad

**Archivo:** `servidor-dotnet/Models/Request.cs`

```csharp
public class Request
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string InitiativeId { get; set; } = "";
    public string ApplicantId { get; set; } = "";
    public Initiative Initiative { get; set; } = null!;
    public User Applicant { get; set; } = null!;
    public string Message { get; set; } = "";
    public string MainSkill { get; set; } = "";
    public string DesiredRole { get; set; } = "";
    public string Availability { get; set; } = "media";
    public string Status { get; set; } = "pendiente";
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### Los DTO de entrada y de salida de la misma ruta

**Archivo:** `servidor-dotnet/DTOs/RequestDtos.cs`

```csharp
public record RequestDto(
    string? Message,
    string? MainSkill,
    string? DesiredRole,
    string? Availability
);

public record InitiativeRefDto(string Id, string Title);
public record ApplicantRefDto(string Id, string Name, string Career);

public record RequestResponseDto(
    string Id,
    InitiativeRefDto Initiative,
    ApplicantRefDto Applicant,
    string Message,
    string MainSkill,
    string DesiredRole,
    string Availability,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ResolvedAt
);
```

### Qué campos difieren y por qué

- La entrada (RequestDto) tiene solo 4 campos. Id, ApplicantId, Status, ResolvedAt, CreatedAt y UpdatedAt no se aceptan del cliente: los decide el servidor (el solicitante sale del token, el estado inicial es pendiente, las fechas las pone el servidor). Así nadie puede enviar un Status = "aceptada" ni hacerse pasar por otro usuario.

- La salida (RequestResponseDto) agrega Id, Status y las fechas, y aplana las relaciones: en lugar de las entidades completas Initiative y Applicant, devuelve InitiativeRefDto (id y título) y ApplicantRefDto (id, nombre y carrera), que es lo que define el contrato y usan las pantallas de React.

- Quedan fuera de la salida el correo del solicitante, su biografía, su hash de contraseña y las demás columnas de la iniciativa.

### Dónde se convierte la entidad en DTO

**Archivo:** `servidor-dotnet/Services/RequestService.cs`

```csharp
private static readonly Expression<Func<Req, RequestResponseDto>> ToDto =
    r => new RequestResponseDto( /* ... */ );

private static readonly Func<Req, RequestResponseDto> Map =
    ToDto.Compile();
```

La conversión de entrada ocurre en Apply (DTO → entidad, con Trim a cada texto). La de salida está definida una sola vez en la expresión ToDto, y se usa de dos formas: en las consultas (.Select(ToDto)) EF la traduce a SQL, de modo que la base devuelve solo las columnas necesarias (se vio en el SELECT de la pregunta 2, que no incluye Email ni PasswordHash); y compilada como Map cuando la entidad ya está en memoria, por ejemplo justo después de crear o editar una solicitud. Así la conversión no se repite en cada método.

### Qué problema tendría devolver la entidad directamente

- Exposición de datos sensibles: Request.Applicant es un User completo, con PasswordHash, correo y otros campos. En este proyecto PasswordHash tiene [JsonIgnore], pero eso es un parche en la entidad; con un DTO el campo ni siquiera existe en la respuesta.

- Ciclos de navegación: Request → Initiative → Owner → ... pueden generar referencias circulares al serializar o arrastrar grafos enormes.

- Sobre-publicación (overposting): si la ruta recibiera la entidad, el cliente podría enviar Status, ApplicantId o Id y cambiarlos.

- Más datos de los necesarios: para devolver la entidad habría que traerla completa de la base (con Include), en lugar de pedir solo las columnas del contrato.

- Acoplamiento: cualquier cambio en la tabla cambiaría el contrato de la API y rompería el cliente React.

## Pregunta 4. Records

### Records del proyecto

**Archivo:** `servidor-dotnet/DTOs/RequestDtos.cs`

```csharp
public record RequestDto(
    string? Message,
    string? MainSkill,
    string? DesiredRole,
    string? Availability
);

public record PagedResponseDto<T>(
    List<T> Data,
    int Page,
    int Size,
    int Total,
    int TotalPages
);
```

**Archivo:** `servidor-dotnet/Controllers/AuthController.cs`

```csharp
public record LoginDto(
    string? Email,
    string? Password
);
```

También son records RequestResponseDto, InitiativeRefDto, ApplicantRefDto (todos vistos en la pregunta 3), InitiativeDto, ProjectDto y RegisterDto. Además ServiceResult<T> (Services/ServiceResult.cs) está declarado como record.

### Por qué record y no class

Un DTO es un contenedor de datos que viaja entre el cliente y el servidor, o entre el servicio y el controlador: no tiene comportamiento ni identidad propia, solo valores. El record permite declararlo en pocas líneas y expresa esa intención. Además evita que cualquier parte del código lo modifique por accidente después de creado.

### Qué significa que sean inmutables

Con la declaración posicional, las propiedades se crean como init: solo se pueden asignar al construir el objeto. Una vez que ASP.NET crea el RequestDto con el JSON recibido, no se puede hacer dto.Message = "otro"; si se necesita una variante, se crea una copia con la expresión with. Esto da seguridad: lo que validó el servicio es exactamente lo que se usa después, y una respuesta como PagedResponseDto no cambia entre que el servicio la arma y el controlador la envía.

### Qué genera el compilador a partir de la declaración posicional

- Un constructor con los parámetros en ese orden, y una propiedad pública init por cada parámetro.

- Equals y GetHashCode basados en el valor: dos LoginDto con el mismo correo y contraseña son iguales.

- Un ToString legible con los nombres y valores de las propiedades.

- Un método Deconstruct, para descomponer el record en variables, y un constructor de copia que respalda la expresión with.

En los DTO de entrada todos los parámetros son anulables (string?) a propósito: si el cliente omite un campo, el JSON se enlaza igual y el servicio responde con un 400 en el formato del contrato, en lugar de que el framework devuelva su propio error de enlace. En los DTO de salida (RequestResponseDto) no son anulables, porque el servidor siempre sabe esos valores.

### Por qué las entidades de EF no son records

- EF necesita propiedades que pueda modificar: carga las filas y asigna sus valores, y al guardar compara el estado actual contra el original (por ejemplo, Apply cambia request.Message sobre una entidad rastreada, y el UPDATE de la pregunta 2 sale de esa comparación). Con propiedades init e inmutabilidad eso no encaja con el patrón de traer, cambiar y guardar.

- La igualdad por valor de los records choca con el seguimiento de cambios: EF distingue entidades por su identidad (la llave primaria y la referencia del objeto), y no por la coincidencia de todos sus campos.

- Las entidades tienen propiedades de navegación (Initiative, Applicant) y relaciones circulares; la igualdad y el ToString generados por un record podrían recorrerlas de forma recursiva o costosa.

## Pregunta 5. Comparación de los dos servidores y de las dos bases de datos

### La misma operación: crear una solicitud de participación

**Archivo:** `servidor/src/services/requestService.js (Express y MongoDB)`

```javascript
async create(initiativeId, body, user) {
  const { ini } = await loadVisible(initiativeId, user._id);
  const data = validateBody(body);
  if (ini.archived || ini.status === "completada")
    throw conflict("INITIATIVE_CLOSED", "Esta iniciativa ya no recibe solicitudes.");
  if (isOwner(ini, user._id))
    throw conflict("OWN_INITIATIVE", "No puedes solicitar participar en tu propia iniciativa.");
  if (isMember(ini, user._id))
    throw conflict("ALREADY_MEMBER", "Ya formas parte del equipo de esta iniciativa.");
  if (await repo.findPending(ini._id, user._id))
    throw conflict("DUPLICATE_REQUEST", "Ya tienes una solicitud pendiente para esta iniciativa.");
  const created = await repo.create({ ...data, initiative: ini._id, applicant: user._id });
  return requestDto(created);
}
```

**Archivo:** `servidor/src/repositories/requestRepository.js`

```javascript
create: async (data) => {
  const doc = await Request.create(data);
  return Request.findById(doc._id).populate(populate);
},
```

**Archivo:** `servidor-dotnet/Services/RequestService.cs (ASP.NET Core, EF Core y SQLite)`

```csharp
if (!Valid(dto))
    return Fail<RequestResponseDto>(400, "VALIDATION_ERROR",
        "Revisa los datos de la solicitud.");
// ... mismas reglas: INITIATIVE_CLOSED, OWN_INITIATIVE, ALREADY_MEMBER, DUPLICATE_REQUEST
var request = new Req { /* ... */ Status = "pendiente" };
Apply(request, dto);
_db.Requests.Add(request);
await _db.SaveChangesAsync();
return ServiceResult<RequestResponseDto>.Success(Map(request), 201);
```

Las reglas de negocio y los códigos de error son los mismos en los dos servidores, porque el contrato de la API no cambió. Lo que cambia es quién hace el trabajo de cada paso.

### Qué había que construir a mano en uno que el otro resuelve

- **En Express **construimos nosotras la infraestructura: la clase Validator con validateBody, parsePaging y pageResult (utils/validation.js); la clase HttpError con sus ayudantes badRequest, forbidden, notFound y conflict (utils/httpError.js); el middleware errorHandler, que convierte esos errores en el formato del contrato y evita enviar trazas al cliente (incluso traduce el error 11000 de duplicados de Mongo); y los serializadores como requestDto. El servicio reporta los errores lanzando excepciones, y el servidor se organiza en capas por convención, porque Express no impone ninguna.

- **En ASP.NET Core **el framework resuelve el enrutamiento por atributos ([HttpPost("...")]), el enlace del JSON a un record (model binding) sin escribir código para leer el cuerpo, la inyección de dependencias del AppDbContext y de los servicios por constructor, el hash de contraseñas con PasswordHasher, las transacciones, las migraciones que crean y versionan el esquema, la traducción de LINQ a SQL y el seguimiento de cambios para guardar solo lo modificado.

- **Lo que en .NET igual hubo que escribir a mano: **ApiError para reproducir el formato de error del contrato, la validación en Valid(dto), la lectura del token en CurrentUser y el tipo ServiceResult, con el que el servicio devuelve éxito o error sin lanzar excepciones. Se decidió mantener el formato exacto de Express y no la validación automática de ASP.NET.

### Cómo se guardaba una relación en MongoDB y cómo se guarda ahora

**Miembros del equipo (iniciativa ↔ usuarios). **En MongoDB el equipo se incrustaba dentro del documento de la iniciativa, como un arreglo de subdocumentos que apuntan al usuario:

**Archivo:** `servidor/src/models/Initiative.js`

```javascript
// El equipo se EMBEBE: es pequeño (máx. ~20), siempre se lee junto con la iniciativa
const memberSchema = new Schema(
  {
    user: { type: Schema.Types.ObjectId, ref: "User", required: true },
    role: { type: String, enum: ["propietario", "miembro"], default: "miembro" },
    joinedAt: { type: Date, default: Date.now },
  },
  { _id: false }
);
// ...
skills: [{ type: Schema.Types.ObjectId, ref: "Skill" }],
members: [memberSchema],
```

Las competencias de la iniciativa eran un arreglo de referencias (ObjectId) a la colección skills, y las solicitudes eran una colección aparte con referencias a la iniciativa y al solicitante. Ahora, en tablas, esas mismas relaciones se resuelven así:

**Archivo:** `servidor-dotnet/Data/AppDbContext.cs`

```csharp
modelBuilder.Entity<InitiativeSkill>()
    .HasKey(x => new { x.InitiativeId, x.SkillId });

modelBuilder.Entity<TeamMember>()
    .HasKey(x => new { x.InitiativeId, x.UserId });
```

- Los miembros pasaron a ser la tabla TeamMembers (llave compuesta InitiativeId + UserId, con Role y JoinedAt) y llaves foráneas a Initiatives y Users: de un subdocumento incrustado a filas relacionadas. Cuando el dueño acepta una solicitud, EF ejecuta en la misma transacción el UPDATE de la solicitud y este INSERT: INSERT INTO "TeamMembers" ("InitiativeId", "UserId", "JoinedAt", "Role").

- Las competencias pasaron a la tabla intermedia InitiativeSkills, que resuelve la relación muchos a muchos.

- Las solicitudes pasaron a la tabla Requests con dos llaves foráneas, igual que antes eran referencias.

- La regla de una sola solicitud pendiente se mantiene: en Mongo era un índice único con partialFilterExpression (status pendiente), y en SQL es un índice único con HasFilter("Status" = 'pendiente').

### Qué se ganó y qué se perdió con cada base de datos

**MongoDB. **Se gana flexibilidad: no hay migraciones, el documento de la iniciativa trae el equipo incrustado y se lee con una sola consulta, y los arreglos (tags, skills) se guardan tal cual. Se pierde integridad: la base no obliga a que un ObjectId apunte a algo que existe, no hay llaves foráneas, y las relaciones entre colecciones se resuelven en la aplicación con populate (consultas adicionales). Las operaciones que tocan varios documentos, como aceptar una solicitud y agregar al miembro, requieren cuidado para mantenerse consistentes; en Express se resolvió con un cambio de estado atómico (updateOne solo si la solicitud sigue pendiente) seguido de otra escritura.

**SQL (SQLite con EF Core; el mismo modelo se probó antes en SQL Server). **Se gana integridad referencial (llaves foráneas y restricciones únicas que la propia base hace cumplir), transacciones entre tablas (aceptar una solicitud, actualizar la iniciativa y crear el TeamMember ocurren juntas o no ocurren), consultas con JOIN con filtrado y paginación en la base, y un esquema versionado con migraciones que cualquiera puede reconstruir. Se pierde flexibilidad: cambiar el modelo exige una migración, los datos anidados hay que repartirlos en varias tablas, y las relaciones se tienen que mapear con entidades y navegaciones.

En conclusión, para este dominio (usuarios, iniciativas, equipos y solicitudes con reglas que dependen unas de otras) el modelo relacional ofrece más garantías, mientras que MongoDB fue más rápido para arrancar y más cómodo mientras el modelo todavía cambiaba.
