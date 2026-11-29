# Pruebas del avance final

## Comprobaciones manuales realizadas

| Flujo | Resultado observado |
|---|---|
| Compilación .NET y endpoint health | Correcto |
| Registro, inicio, consulta y cierre de sesión | Correcto |
| Edición de perfil y búsqueda por competencia | Correcto |
| Creación, edición y filtros de iniciativas | Correcto |
| Solicitud de participación y consulta | Correcto |
| Solicitud duplicada y aceptación sin permiso | Rechazadas |
| Aceptación por propietario e incorporación al equipo | Correcto |
| Conversión de iniciativa con dos miembros | Correcto |
| Listado y detalle de proyectos en React | Correcto |
| Consulta de repositorio público GitHub | Correcto |

## Reproducción

Registrar dos usuarios. Con el primero, crear una iniciativa pública con capacidad para dos o más personas. Con el segundo, enviar una solicitud. Volver al propietario, aceptar y comprobar el equipo. Convertir en proyecto y consultar su detalle con un repositorio público válido.

## Revisión pendiente

La colección Postman original usa el puerto 4000 y datos del seed MongoDB. No se ha ejecutado íntegramente contra .NET. El contrato congelado se conserva sin cambios. En la copia de código revisada se detectaron diferencias: código VALIDATION en lugar de VALIDATION_ERROR, tamaño máximo de página 100 en lugar de 50 y estado de proyecto pausado adicional. Se requiere corregir o verificar estas diferencias, así como los formatos de error, permisos, visibilidad, cancelación, rechazo, archivado y desactivación. La rúbrica específica final aún no se ha contrastado.
