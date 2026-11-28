using FitTrack.Core.Datos;
using FitTrack.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Core.Auditoria;

public class ServicioAuditoria
{
    private readonly ContextoBD _db;

    public ServicioAuditoria(ContextoBD db)
    {
        _db = db;
    }

    // Devuelve los registros de auditoría. Solo el Administrador puede consultar.
    // El filtrado lo hace el servicio, igual que HistorialAsync en el resumen.
    public async Task<List<RegistroAuditoria>?> ConsultarAsync(Usuario consultante, int? usuarioId, string? entidad, DateOnly? desde, DateOnly? hasta)
    {
        // La regla vive en el servicio, no solo en el controlador.
        if (consultante.Rol != Rol.Administrador)
            return null;

        // La regla de rango también vive en el servicio; el controlador solo traduce el error.
        if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
            throw new ArgumentException("La fecha desde no puede ser mayor que hasta.");

        IQueryable<RegistroAuditoria> consulta = _db.RegistrosAuditoria.AsNoTracking();

        if (usuarioId.HasValue)
            consulta = consulta.Where(r => r.UsuarioId == usuarioId.Value);

        if (!string.IsNullOrWhiteSpace(entidad))
            consulta = consulta.Where(r => r.Entidad == entidad);

        if (desde.HasValue)
        {
            DateTime inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(r => r.Fecha >= inicio);
        }

        if (hasta.HasValue)
        {
            // Se usa el último instante del día en vez de AddDays(1): así
            // hasta = 9999-12-31 (DateOnly.MaxValue) no desborda el DateTime.
            DateTime fin = hasta.Value.ToDateTime(TimeOnly.MaxValue);
            consulta = consulta.Where(r => r.Fecha <= fin);
        }

        return await consulta
            .OrderByDescending(r => r.Fecha)
            .ToListAsync();
    }
}
