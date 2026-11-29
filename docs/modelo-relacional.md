# Modelo relacional — avance final

SQLite mediante Entity Framework Core 8. El esquema se crea mediante migraciones. Las entidades principales usan UUID de texto; las relaciones intermedias usan claves compuestas.

| Tabla | Clave primaria | Relaciones y restricciones |
|---|---|---|
| Users | Id | Email único; perfil, hash de contraseña y estado activo |
| Skills | Id | Key normalizada única |
| UserSkills | UserId, SkillId | FK a Users y Skills; Level |
| Initiatives | Id | OwnerId → Users; visibilidad, estado, Tags como JSON, Archived |
| InitiativeSkills | InitiativeId, SkillId | FK a Initiatives y Skills |
| TeamMembers | InitiativeId, UserId | FK a Initiatives y Users; Role y JoinedAt |
| Requests | Id | InitiativeId → Initiatives; ApplicantId → Users; índice único parcial para estado pendiente |
| Projects | Id | InitiativeId → Initiatives (único); OwnerId → Users |
| Sessions | Id | UserId → Users; TokenHash único; índice de expiración |

## Relaciones

- Un usuario puede ser propietario de varias iniciativas y proyectos.
- Usuarios e iniciativas se relacionan con competencias mediante tablas intermedias N:M.
- Usuarios e iniciativas se relacionan mediante TeamMembers (N:M).
- Cada iniciativa puede tener varias solicitudes y como máximo un proyecto.
- Cada usuario puede tener varias sesiones.

Las claves foráneas usan DeleteBehavior.Restrict. La aceptación de solicitudes y la incorporación al equipo se realizan en una transacción. La conversión a proyecto exige un miembro adicional al propietario. Los datos históricos de MongoDB no se importan automáticamente.
