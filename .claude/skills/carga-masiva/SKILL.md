---
name: carga-masiva
description: Cómo implementar la carga masiva de usuarios y socios (xlsx/csv) en Viamatica — MiniExcel, plantillas, validación fila por fila con los managers de dominio, una unidad de trabajo por fila, ImportResultDto y el componente vm-file-upload. Úsalo siempre que trabajes en importación de archivos, plantillas descargables, ImportController o la UI de carga masiva.
---

# Carga masiva (usuarios y socios)

## Backend

- `Web.Core/Controllers/ImportController.cs` (único caso de controller para upload):
  - `POST api/import/users` · `POST api/import/members` (`IFormFile file`) → `ImportResultDto`.
  - `GET api/import/{users|members}/template?format=xlsx|csv` → archivo con encabezados y una fila de ejemplo.
  - Permisos: `Pages.Security.Users.Import`, `Pages.Members.Members.Import`.
- La lógica vive en `Application/App/{Modulo}/{Recurso}/Import/{Recurso}ImportService.cs`; el controller sólo recibe el stream y delega.
- Lectura con **MiniExcel** (Apache-2.0): `MiniExcel.QueryAsync<RowDto>(stream, excelType: ExcelType.XLSX|CSV)`.
- Límites: 5 MB, 1000 filas, extensiones `.xlsx`/`.csv`; rechazar antes de procesar con mensaje localizado.

## Validación por fila

```csharp
foreach (var (row, index) in rows.Select((r, i) => (r, i + 2))) // fila 1 = encabezado
{
    using var uow = _unitOfWorkManager.Begin(TransactionScopeOption.RequiresNew);
    try
    {
        await _memberManager.RegisterAsync(…row…);   // mismas reglas que el alta manual
        await uow.CompleteAsync();
        result.AddSuccess(index);
    }
    catch (UserFriendlyException ex) { result.AddError(index, ex.Message); }
}
```

- **Una UoW por fila**: una fila mala no revierte las buenas.
- Las reglas son las del dominio (managers/VO); el import **no** reimplementa validaciones.
- Duplicados dentro del mismo archivo: detectar antes (por identificación / usuario) y reportarlos.
- Usuarios: si no viene contraseña se genera una que cumple la regla y se envía correo de restablecimiento; lo que sube un Supervisor queda **PEN** (pendiente de aprobación).
- Nunca loguear filas completas (tienen correo/identificación).

## `ImportResultDto`

```json
{ "total": 120, "succeeded": 117, "failed": 3,
  "errors": [ { "row": 14, "field": "Identification", "message": "La identificación ya está registrada" } ] }
```

## Columnas de plantilla

| Usuarios | Socios |
|---|---|
| UserName, Name, Surname, EmailAddress, Identification, Role, Password (opcional) | Identification, FirstName, LastName, BirthDate (yyyy-MM-dd), Address, Phone, Email, EmergencyContactName, EmergencyContactPhone |

## Trampas de CSV

- Delimitador `;` o `,` (detectar por encabezado); UTF-8 con o sin BOM.
- Fechas en ISO `yyyy-MM-dd`; rechazar otros formatos con mensaje claro.
- Identificaciones con ceros a la izquierda: leer como texto (en xlsx la plantilla define la columna como texto).
- Espacios: `Trim()` en todos los campos.

## Frontend

- Modal de importación: `vm-file-upload` (accept `.xlsx,.csv`, 5 MB) + botón "Descargar plantilla" + `vm-import-result` con la tabla de errores.
- Upload con `HttpClient` directo (multipart) — es el único caso permitido además de SignalR.
- Al terminar: refrescar el grid y `notify.success` con el resumen.

## Pruebas

- Unitarias: archivo con filas buenas y malas → conteos y mensajes correctos; límite de filas; extensión inválida.
- Muestras en `postman/samples/{usuarios,socios}-{ok,errores}.{xlsx,csv}`.
