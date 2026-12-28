using System.Globalization;
using FitTrack.Api.Seguridad;
using FitTrack.Core.Usuarios;
using FitTrack.Negocio.Resumenes;
using Microsoft.AspNetCore.Mvc;

namespace FitTrack.Api.Controllers;

// Esta única línea exige sesión válida en TODAS las operaciones de este controlador.
// Cada usuario registra comidas solo en SU propio resumen: el usuario sale de la sesión.
[RequiereSesion]
[ApiController]
[Route("api/resumen")]
public class ResumenController : ControllerBase
{
    private readonly ServicioResumen _resumen;

    public ResumenController(ServicioResumen resumen)
    {
        _resumen = resumen;
    }

    // El atributo ya validó la sesión y dejó aquí al usuario que hace la petición.
    private Usuario UsuarioActual => (Usuario)HttpContext.Items["Usuario"]!;

    // GET /api/resumen/hoy?fecha=AAAA-MM-DD
    [HttpGet("hoy")]
    public async Task<IActionResult> Hoy([FromQuery] string? fecha = null)
    {
        DateOnly fechaElegida = DateOnly.FromDateTime(DateTime.Now);

        if (!string.IsNullOrWhiteSpace(fecha))
        {
            if (!DateOnly.TryParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaElegida))
                return BadRequest(new { mensaje = "Fecha no válida. Usa el formato AAAA-MM-DD." });
        }

        DatosDia? datos = await _resumen.ObtenerHoyAsync(UsuarioActual.Id, fechaElegida);

        if (datos == null)
            return NotFound(new { mensaje = "No hay comidas registradas en esa fecha." });

        // Lo que queda de cada meta. Si sale negativo significa que se pasó de la meta.
        var restante = new
        {
            calorias = Math.Round(datos.Perfil.CaloriasMeta - datos.Resumen.CaloriasAcumuladas, 1),
            proteinas = Math.Round(datos.Perfil.ProteinaMeta - datos.Resumen.ProteinasAcumuladas, 1),
            carbohidratos = Math.Round(datos.Perfil.CarbohidratosMeta - datos.Resumen.CarbohidratosAcumulados, 1),
            grasas = Math.Round(datos.Perfil.GrasasMeta - datos.Resumen.GrasasAcumuladas, 1)
        };

        // Solo se copian los campos que se muestran al cliente.
        var comidas = datos.Comidas.Select(c => new
        {
            id = c.Id,
            alimento = c.Alimento != null ? c.Alimento.Nombre : "",
            gramos = c.Gramos,
            calorias = c.Calorias,
            proteinas = c.Proteinas,
            carbohidratos = c.Carbohidratos,
            grasas = c.Grasas
        });

        return Ok(new
        {
            fecha = datos.Resumen.Fecha,
            estado = datos.Resumen.EstadoActual.ToString(),
            consumido = new
            {
                calorias = datos.Resumen.CaloriasAcumuladas,
                proteinas = datos.Resumen.ProteinasAcumuladas,
                carbohidratos = datos.Resumen.CarbohidratosAcumulados,
                grasas = datos.Resumen.GrasasAcumuladas
            },
            metas = new
            {
                calorias = datos.Perfil.CaloriasMeta,
                proteinas = datos.Perfil.ProteinaMeta,
                carbohidratos = datos.Perfil.CarbohidratosMeta,
                grasas = datos.Perfil.GrasasMeta
            },
            restante,
            comidas
        });
    }

    // POST /api/resumen/comida
    [HttpPost("comida")]
    public async Task<IActionResult> RegistrarComida(ComidaDto dto)
    {
        Resultado r = await _resumen.RegistrarComidaAsync(UsuarioActual.Id, dto.AlimentoId, dto.Gramos);

        return r.Exito ? Ok(new { mensaje = r.Mensaje }) : BadRequest(new { mensaje = r.Mensaje });
    }

    // DELETE /api/resumen/comida/{id}
    [HttpDelete("comida/{id}")]
    public async Task<IActionResult> EliminarComida(int id)
    {
        Resultado r = await _resumen.EliminarComidaAsync(UsuarioActual.Id, id);

        return r.Exito ? Ok(new { mensaje = r.Mensaje }) : BadRequest(new { mensaje = r.Mensaje });
    }

    // GET /api/resumen/historial
    [HttpGet("historial")]
    public async Task<IActionResult> Historial()
    {
        List<ResumenDiario> resumenes = await _resumen.HistorialAsync(UsuarioActual);

        // Solo se copian los campos que se muestran al cliente.
        var lista = resumenes.Select(r => new
        {
            fecha = r.Fecha,
            calorias = r.CaloriasAcumuladas,
            proteinas = r.ProteinasAcumuladas,
            carbohidratos = r.CarbohidratosAcumulados,
            grasas = r.GrasasAcumuladas,
            estado = r.EstadoActual.ToString()
        });

        return Ok(lista);
    }

    // GET /api/resumen/promedio?periodo=semana|mes
    [HttpGet("promedio")]
    public async Task<IActionResult> Promedio([FromQuery] string? periodo)
    {
        // El periodo solo puede ser semana (7 días) o mes (30 días).
        int dias;

        if (periodo == "semana")
            dias = 7;
        else if (periodo == "mes")
            dias = 30;
        else
            return BadRequest(new { mensaje = "Periodo no válido. Usa semana o mes." });

        PromedioPeriodo promedio = await _resumen.PromedioAsync(UsuarioActual, dias);

        return Ok(new
        {
            periodo,
            diasRegistrados = promedio.DiasRegistrados,
            promedio = new
            {
                calorias = promedio.Calorias,
                proteinas = promedio.Proteinas,
                carbohidratos = promedio.Carbohidratos,
                grasas = promedio.Grasas
            }
        });
    }
}

// El "molde" del JSON que llega en el cuerpo de la petición.
public class ComidaDto
{
    public int AlimentoId { get; set; }
    public double Gramos { get; set; }
}
