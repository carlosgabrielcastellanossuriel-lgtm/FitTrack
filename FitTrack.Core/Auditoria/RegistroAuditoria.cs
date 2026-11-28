namespace FitTrack.Core.Auditoria;

// Un paso del historial de auditoría: quién hizo qué, sobre qué registro
// y qué valor tenía antes y después. Entidad es solo texto; no se referencia
// la entidad concreta porque vive en proyectos que Core no puede ver.
public class RegistroAuditoria
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }          // quién actuó
    public required string Accion { get; set; }
    public required string Entidad { get; set; }
    public int EntidadId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;   // valor inicial: fecha/hora actual
    public required string ValorAnterior { get; set; }
    public required string ValorNuevo { get; set; }
}
