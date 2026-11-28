using FitTrack.Api.Seguridad;
using FitTrack.Core.Auditoria;
using FitTrack.Core.Usuarios;
using Microsoft.AspNetCore.Mvc;

namespace FitTrack.Api.Controllers;

// Requiere sesión válida en todas las operaciones de este controlador.
[RequiereSesion]
[ApiController]
[Route("api/auditoria")]
public class AuditoriaController : ControllerBase
{
    private readonly ServicioAuditoria _auditoria;

    public AuditoriaController(ServicioAuditoria auditoria)
    {
        _auditoria = auditoria;
    }

    // El atributo ya validó la sesión y dejó aquí al usuario que hace la petición.
    private Usuario UsuarioActual => (Usuario)HttpContext.Items["Usuario"]!;

    // GET /api/auditoria?usuarioId=1&entidad=Usuario&desde=2026-11-01&hasta=2026-11-30   (RF-AUD-01, RF-AUD-06, RF-AUD-07)
    [HttpGet]
    [RequiereRol(Rol.Administrador)]
    public async Task<IActionResult> Consultar(int? usuarioId, string? entidad, DateOnly? desde, DateOnly? hasta)
    {
        if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
            return BadRequest(new { mensaje = "La fecha desde no puede ser mayor que hasta." });

        List<RegistroAuditoria>? registros = await _auditoria.ConsultarAsync(UsuarioActual, usuarioId, entidad, desde, hasta);

        if (registros == null)
            return StatusCode(403, new { mensaje = "No tienes permiso." });

        // Se devuelven todos los campos del registro.
        return Ok(registros);
    }
}
