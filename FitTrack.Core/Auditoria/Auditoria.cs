using FitTrack.Core.Datos;

namespace FitTrack.Core.Auditoria;

// Punto único para registrar auditoría: solo agrega al contexto, nunca guarda.
// Quien llama decide cuándo guardar (junto con su propio cambio).
public static class Auditoria
{
    public static void Registrar(ContextoBD db, int usuarioId, string accion, string entidad, int entidadId, string anterior, string nuevo)
    {
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            UsuarioId = usuarioId,
            Accion = accion,
            Entidad = entidad,
            EntidadId = entidadId,
            Fecha = DateTime.UtcNow,
            ValorAnterior = anterior,
            ValorNuevo = nuevo
        });
    }
}
