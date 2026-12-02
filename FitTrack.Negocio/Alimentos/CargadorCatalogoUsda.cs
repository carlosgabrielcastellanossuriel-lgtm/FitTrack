using System.Reflection;
using System.Text;
using System.Text.Json;
using FitTrack.Core.Datos;
using FitTrack.Core.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Negocio.Alimentos;

// Carga el catálogo inicial de alimentos básicos desde un JSON (USDA SR Legacy).
public class CargadorCatalogoUsda
{
    private const string NombreRecurso = "FitTrack.Negocio.Alimentos.Datos.alimentos-usda-sr-legacy.json";
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    private readonly ContextoBD _db;

    public CargadorCatalogoUsda(ContextoBD db)
    {
        _db = db;
    }

    // Lee el JSON embebido dentro del ensamblado de FitTrack.Negocio.
    public static string LeerRecursoEmbebido()
    {
        Assembly ensamblado = typeof(CargadorCatalogoUsda).Assembly;
        using Stream? flujo = ensamblado.GetManifestResourceStream(NombreRecurso);
        if (flujo == null)
            throw new InvalidOperationException($"No se encontró el recurso embebido '{NombreRecurso}'.");

        using StreamReader lector = new StreamReader(flujo, Encoding.UTF8);
        return lector.ReadToEnd();
    }

    // Carga los alimentos del texto JSON como básicos (UsuarioCreadorId = null), omitiendo nombres básicos existentes.
    public async Task<Resultado> CargarDesdeJsonAsync(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Resultado.Error("El catálogo JSON está vacío.");

        List<AlimentoCatalogo>? elementos;
        try
        {
            elementos = JsonSerializer.Deserialize<List<AlimentoCatalogo>>(json, OpcionesJson);
        }
        catch (JsonException)
        {
            return Resultado.Error("El catálogo JSON no tiene un formato válido.");
        }

        if (elementos == null)
            return Resultado.Error("El catálogo JSON no tiene un formato válido.");

        List<string> nombresExistentes = await _db.Set<Alimento>()
            .AsNoTracking()
            .Where(a => a.UsuarioCreadorId == null)
            .Select(a => a.Nombre)
            .ToListAsync();

        HashSet<string> existentes = new HashSet<string>(nombresExistentes, StringComparer.OrdinalIgnoreCase);
        List<Alimento> nuevos = new List<Alimento>();

        foreach (AlimentoCatalogo item in elementos)
        {
            string nombre = (item.Nombre ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                continue;

            if (!(item.Calorias >= 0) || !(item.Proteina >= 0) || !(item.Carbohidratos >= 0) || !(item.Grasas >= 0))
                continue;

            if (!existentes.Add(nombre))
                continue;

            nuevos.Add(new Alimento
            {
                Nombre = nombre,
                CaloriasPor100g = item.Calorias,
                ProteinaPor100g = item.Proteina,
                CarbohidratosPor100g = item.Carbohidratos,
                GrasasPor100g = item.Grasas,
                UsuarioCreadorId = null
            });
        }

        if (nuevos.Count > 0)
        {
            _db.Set<Alimento>().AddRange(nuevos);
            await _db.SaveChangesAsync();
        }

        return Resultado.Ok($"Catálogo cargado: {nuevos.Count} alimentos nuevos.");
    }

    private sealed class AlimentoCatalogo
    {
        public string? Nombre { get; set; }
        public double Calorias { get; set; }
        public double Proteina { get; set; }
        public double Carbohidratos { get; set; }
        public double Grasas { get; set; }
    }
}
