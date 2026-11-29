# Bitácora de delegación — Asignación 4

**Asignación:** Historial de auditoría
**Curso:** Programación III (ITLA)
**Rama:** `docs/bitacora-asignacion-4`
**Tag de entrega:** `asignacion-4`

La tarea se delegó en 5 prompts, uno por Pull Request: construir el historial de auditoría con la entidad `RegistroAuditoria`, el método estático `Auditoria.Registrar` sin `SaveChanges`, `ServicioAuditoria` con solo consulta, `AuditoriaController` con un solo GET, auditoría de permisos, documentos, usuarios y contraseñas, y las pruebas.

---

## Qué se pidió

Reglas principales dadas al agente:

- Llamar a `Registrar` antes del `SaveChangesAsync` de la operación auditada, de modo que el registro se guarde junto con el cambio.
- Nunca guardar contraseña, hash ni código; solo los campos permitidos de la auditoría.
- La consulta solo para Administrador, y la regla dentro del servicio (no solo en el controlador).
- Sin operaciones de editar ni borrar sobre los registros de auditoría.

## Qué devolvió

Según la verificación del código:

- Entidad `RegistroAuditoria` en `FitTrack.Core/Auditoria/`.
- `ServicioAuditoria` con únicamente `ConsultarAsync` (sin editar ni borrar).
- `AuditoriaController` con un solo GET (`/api/auditoria`).
- Migración `AgregarAuditoria` en `FitTrack.Core/Migrations`.
- Auditoría aplicada a permisos, documentos, usuarios y contraseñas.
- Secciones "## Auditoría" y "Pruebas" en el README.
- 58 pruebas pasando, 0 fallos.

## Error del agente (caso ilustrativo)

Al auditar `SubirAsync`, el agente llamó a `Registrar` antes de guardar el documento, así que `EntidadId` quedó en 0 porque el `Id` aún no existía. Se detectó porque la prueba RF_AUD_03 de subir documento, que compara el `EntidadId` del registro con el `Id` del documento, falló (Expected: el id del documento, Actual: 0). Se corrigió pidiendo guardar primero el documento, luego llamar a `Registrar` con el `Id` ya generado y hacer un segundo `SaveChangesAsync`.

## Paralelo con git

| Registro de auditoría de FitTrack | Commit de git |
|---|---|
| Usuario que actuó (UsuarioId) | Autor |
| Acción | Mensaje |
| Fecha y hora | Fecha |
| Id del registro | Identificador (hash) |
| ValorAnterior y ValorNuevo | Diff (líneas - y +) |

El commit guarda el padre y todo el contenido de los archivos, y se puede reescribir con amend o rebase, y su autor lo declara quien lo hace; el registro guarda campos estructurados (entidad, id, valores) y la aplicación no lo puede editar ni borrar.

## Verificación

Comandos usados desde la raíz del repositorio:

```powershell
dotnet build
dotnet test FitTrack.Tests
```

Resultado: 58 pruebas pasadas, 0 fallos.
