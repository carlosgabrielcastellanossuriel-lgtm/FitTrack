using FitTrack.Core.Datos;
using FitTrack.Core.Notificaciones;
using FitTrack.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Core.Permisos;

public class ServicioPermisos
{
    private readonly ContextoBD _db;
    private readonly ServicioNotificaciones _notificaciones;

    public ServicioPermisos(ContextoBD db, ServicioNotificaciones notificaciones)
    {
        _db = db;
        _notificaciones = notificaciones;
    }

    // ---------- CREAR SOLICITUD (RF-GP-01) ----------
    public async Task<Resultado> CrearAsync(Usuario solicitante, Permiso permiso)
    {
        // El permiso debe ser uno de los definidos en el enum.
        if (!Enum.IsDefined(permiso))
            return Resultado.Error("Permiso no válido.");

        SolicitudPermiso solicitud = new()
        {
            SolicitanteId = solicitante.Id,
            Permiso = permiso,
            Estado = EstadoSolicitud.Pendiente,
            FechaCreacion = DateTime.UtcNow
        };

        _db.SolicitudesPermiso.Add(solicitud);
        await _db.SaveChangesAsync();

        await _notificaciones.NotificarAdministradoresAsync(
            "Nueva solicitud de permiso",
            $"{solicitante.Correo} solicitó el permiso {permiso}.");

        return Resultado.Ok("Solicitud de permiso creada.");
    }

    // ---------- LISTAR PENDIENTES (RF-GP-02) ----------
    public async Task<List<SolicitudPermiso>> ListarPendientesAsync(Usuario consultante)
    {
        // AsNoTracking: solo se lee, EF no necesita vigilar estos objetos.
        IQueryable<SolicitudPermiso> consulta = _db.SolicitudesPermiso
            .AsNoTracking()
            .Where(s => s.Estado == EstadoSolicitud.Pendiente);

        // Los no administradores solo ven sus propias solicitudes.
        if (consultante.Rol != Rol.Administrador)
            consulta = consulta.Where(s => s.SolicitanteId == consultante.Id);

        return await consulta
            .OrderBy(s => s.FechaCreacion)
            .ToListAsync();
    }

    // ---------- APROBAR (RF-GP-03, RF-GP-05, RF-GP-06, RF-GP-07) ----------
    public async Task<Resultado> AprobarAsync(int solicitudId, Usuario admin)
    {
        SolicitudPermiso? solicitud = await _db.SolicitudesPermiso.FindAsync(solicitudId);
        if (solicitud == null)
            return Resultado.Error("Solicitud no encontrada.");

        // No puedes resolver tu propia solicitud.
        if (solicitud.SolicitanteId == admin.Id)
            return Resultado.Error("No puedes resolver tu propia solicitud.");

        // Guarda el valor anterior antes de cambiar el estado de la solicitud.
        string estadoAnterior = solicitud.Estado.ToString();

        // Solo se permite la transición Pendiente -> Aprobada.
        if (!solicitud.CambiarEstado(EstadoSolicitud.Aprobada))
            return Resultado.Error("No se puede aprobar la solicitud en su estado actual.");

        solicitud.ResueltoPorId = admin.Id;
        solicitud.FechaResolucion = DateTime.UtcNow;

        // Aplica el permiso: agrega PermisoUsuario si el usuario no lo tiene ya.
        if (!await TieneAsync(solicitud.SolicitanteId, solicitud.Permiso))
        {
            _db.PermisosUsuario.Add(new PermisoUsuario
            {
                UsuarioId = solicitud.SolicitanteId,
                Permiso = solicitud.Permiso
            });
        }

        // Pasa la solicitud a Aplicada.
        solicitud.CambiarEstado(EstadoSolicitud.Aplicada);

        // Registra el cambio de estado en la auditoría (RF-AUD-02) antes de guardar.
        FitTrack.Core.Auditoria.Auditoria.Registrar(_db, admin.Id, "AprobarSolicitud", "SolicitudPermiso", solicitud.Id, estadoAnterior, EstadoSolicitud.Aplicada.ToString());

        // Un solo guardado al final con todo.
        await _db.SaveChangesAsync();

        await _notificaciones.NotificarAsync(
            solicitud.SolicitanteId,
            "Solicitud aprobada",
            $"Tu solicitud del permiso {solicitud.Permiso} fue aprobada.");

        return Resultado.Ok("Permiso aprobado y aplicado.");
    }

    // ---------- RECHAZAR (RF-GP-04) ----------
    public async Task<Resultado> RechazarAsync(int solicitudId, Usuario admin, string motivo)
    {
        // El motivo es obligatorio.
        if (string.IsNullOrWhiteSpace(motivo))
            return Resultado.Error("Debes indicar un motivo para rechazar.");

        SolicitudPermiso? solicitud = await _db.SolicitudesPermiso.FindAsync(solicitudId);
        if (solicitud == null)
            return Resultado.Error("Solicitud no encontrada.");

        // No puedes rechazar tu propia solicitud.
        if (solicitud.SolicitanteId == admin.Id)
            return Resultado.Error("No puedes resolver tu propia solicitud.");

        // Guarda el valor anterior antes de cambiar el estado de la solicitud.
        string estadoAnterior = solicitud.Estado.ToString();

        // Solo se permite la transición Pendiente -> Rechazada.
        if (!solicitud.CambiarEstado(EstadoSolicitud.Rechazada))
            return Resultado.Error("No se puede rechazar la solicitud en su estado actual.");

        solicitud.ResueltoPorId = admin.Id;
        solicitud.FechaResolucion = DateTime.UtcNow;
        solicitud.MotivoRechazo = motivo;

        // Registra el cambio de estado en la auditoría (RF-AUD-03) antes de guardar.
        FitTrack.Core.Auditoria.Auditoria.Registrar(_db, admin.Id, "RechazarSolicitud", "SolicitudPermiso", solicitud.Id, estadoAnterior, EstadoSolicitud.Rechazada.ToString());

        await _db.SaveChangesAsync();

        await _notificaciones.NotificarAsync(
            solicitud.SolicitanteId,
            "Solicitud rechazada",
            $"Tu solicitud del permiso {solicitud.Permiso} fue rechazada. Motivo: {motivo}");

        return Resultado.Ok("Solicitud rechazada.");
    }

    // ---------- TIENE PERMISO ----------
    public async Task<bool> TieneAsync(int usuarioId, Permiso permiso)
    {
        return await _db.PermisosUsuario
            .AnyAsync(p => p.UsuarioId == usuarioId && p.Permiso == permiso);
    }
}
