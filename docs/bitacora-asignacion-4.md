# Bitácora de delegación — Asignación 4


La tarea se delegó en 5 prompts, uno por Pull Request.

---

## Qué se pidió

Reglas principales dadas al agente:

- Nunca guardar contraseña, hash ni código; solo los campos permitidos de la auditoría.
- La consulta solo para Administrador, y la regla dentro del servicio.
- Sin operaciones de editar ni borrar sobre los registros de auditoría.

## Qué devolvió


- Entidad RegistroAuditoria en FitTrack.Core/Auditoria/.
- ServicioAuditoria con únicamente ConsultarAsync.
- AuditoriaController con un solo GET (/api/auditoria).
- Migración `AgregarAuditoria` en FitTrack.Core/Migrations.

## Error del agente

Al auditar SubirAsync, el agente llamó a Registrar antes de guardar el documento, así que EntidadId quedó en 0 porque el Id aún no existía. Se corrigió pidiendo guardar primero el documento, luego llamar a Registrar con el Id ya generado y hacer un segundo


## Verificación

Comandos usados desde la raíz del repositorio:

```powershell
dotnet build
dotnet test FitTrack.Tests
```

Resultado: 58 pruebas pasadas, 0 fallos.
