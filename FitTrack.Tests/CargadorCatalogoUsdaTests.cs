using System.Runtime.CompilerServices;
using FitTrack.Core.Datos;
using FitTrack.Negocio.Alimentos;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Tests;

public class CargadorCatalogoUsdaTests
{
    [ModuleInitializer]
    internal static void RegistrarEntidadesNegocio()
    {
        if (!ContextoBD.EntidadesNegocio.Contains(typeof(Alimento)))
            ContextoBD.EntidadesNegocio.Add(typeof(Alimento));
    }

    private static ContextoBD CrearContexto()
    {
        var options = new DbContextOptionsBuilder<ContextoBD>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ContextoBD(options);
    }

    // Contexto que cuenta cuántas veces se llama SaveChangesAsync.
    private sealed class ContextoBDQueCuenta : ContextoBD
    {
        public ContextoBDQueCuenta(DbContextOptions<ContextoBD> options) : base(options) { }

        public int Guardados { get; private set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            Guardados++;
            return base.SaveChangesAsync(cancellationToken);
        }
    }

    private static ContextoBDQueCuenta CrearContextoQueCuenta()
    {
        var options = new DbContextOptionsBuilder<ContextoBD>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ContextoBDQueCuenta(options);
    }

    [Fact]
    public async Task CargarDesdeJsonAsync_JsonPequeno_CargaComoBasicosConSusValores()
    {
        using var db = CrearContexto();
        var cargador = new CargadorCatalogoUsda(db);

        string json = """
        [
          { "nombre": "Banana, raw", "calorias": 89, "proteina": 1.09, "carbohidratos": 22.84, "grasas": 0.33 },
          { "nombre": "Oats, raw", "calorias": 389, "proteina": 16.89, "carbohidratos": 66.27, "grasas": 6.9 }
        ]
        """;

        var resultado = await cargador.CargarDesdeJsonAsync(json);

        Assert.True(resultado.Exito);
        Assert.Contains("2", resultado.Mensaje);

        List<Alimento> alimentos = await db.Set<Alimento>().OrderBy(a => a.Nombre).ToListAsync();
        Assert.Equal(2, alimentos.Count);
        Assert.All(alimentos, a => Assert.Null(a.UsuarioCreadorId));

        Assert.Equal("Banana, raw", alimentos[0].Nombre);
        Assert.Equal(89, alimentos[0].CaloriasPor100g);
        Assert.Equal(1.09, alimentos[0].ProteinaPor100g);
        Assert.Equal(22.84, alimentos[0].CarbohidratosPor100g);
        Assert.Equal(0.33, alimentos[0].GrasasPor100g);

        Assert.Equal("Oats, raw", alimentos[1].Nombre);
        Assert.Equal(389, alimentos[1].CaloriasPor100g);
        Assert.Equal(16.89, alimentos[1].ProteinaPor100g);
        Assert.Equal(66.27, alimentos[1].CarbohidratosPor100g);
        Assert.Equal(6.9, alimentos[1].GrasasPor100g);
    }

    [Fact]
    public async Task CargarDesdeJsonAsync_EjecutadoDosVeces_NoDuplica()
    {
        using var db = CrearContexto();
        var cargador = new CargadorCatalogoUsda(db);

        string json = """
        [
          { "nombre": "Banana, raw", "calorias": 89, "proteina": 1.09, "carbohidratos": 22.84, "grasas": 0.33 }
        ]
        """;

        var primero = await cargador.CargarDesdeJsonAsync(json);
        var segundo = await cargador.CargarDesdeJsonAsync(json);

        Assert.True(primero.Exito);
        Assert.True(segundo.Exito);
        Assert.Contains("0", segundo.Mensaje);
        Assert.Equal(1, await db.Set<Alimento>().CountAsync());
    }

    [Fact]
    public async Task CargarDesdeJsonAsync_SegundaCarga_NoGuardaNiDuplica()
    {
        using var db = CrearContextoQueCuenta();
        var cargador = new CargadorCatalogoUsda(db);

        string json = """
        [
          { "nombre": "Banana, raw", "calorias": 89, "proteina": 1.09, "carbohidratos": 22.84, "grasas": 0.33 },
          { "nombre": "Apple, raw", "calorias": 52, "proteina": 0.26, "carbohidratos": 13.81, "grasas": 0.17 }
        ]
        """;

        var primero = await cargador.CargarDesdeJsonAsync(json);
        Assert.True(primero.Exito);
        Assert.Contains("2", primero.Mensaje);
        Assert.Equal(1, db.Guardados);

        var segundo = await cargador.CargarDesdeJsonAsync(json);
        Assert.True(segundo.Exito);
        Assert.Contains("0", segundo.Mensaje);

        // La segunda carga no vuelve a guardar: solo consulta los nombres existentes una vez.
        Assert.Equal(1, db.Guardados);
        Assert.Equal(2, await db.Set<Alimento>().CountAsync());
    }

    [Fact]
    public async Task CargarDesdeJsonAsync_NombreBasicoExistente_SeOmite()
    {
        using var db = CrearContexto();
        db.Set<Alimento>().Add(new Alimento
        {
            Nombre = "Banana, raw",
            CaloriasPor100g = 100,
            ProteinaPor100g = 1,
            CarbohidratosPor100g = 25,
            GrasasPor100g = 0,
            UsuarioCreadorId = null
        });
        await db.SaveChangesAsync();

        var cargador = new CargadorCatalogoUsda(db);
        string json = """
        [
          { "nombre": "Banana, raw", "calorias": 89, "proteina": 1.09, "carbohidratos": 22.84, "grasas": 0.33 },
          { "nombre": "Apple, raw", "calorias": 52, "proteina": 0.26, "carbohidratos": 13.81, "grasas": 0.17 }
        ]
        """;

        var resultado = await cargador.CargarDesdeJsonAsync(json);

        Assert.True(resultado.Exito);
        Assert.Contains("1", resultado.Mensaje);

        List<Alimento> alimentos = await db.Set<Alimento>().OrderBy(a => a.Nombre).ToListAsync();
        Assert.Equal(2, alimentos.Count);
        Assert.Equal("Apple, raw", alimentos[0].Nombre);
        Assert.Equal("Banana, raw", alimentos[1].Nombre);
        Assert.Equal(100, alimentos[1].CaloriasPor100g);
    }

    [Fact]
    public async Task CargarDesdeJsonAsync_RecursoEmbebidoReal_TraeEntre300Y400AlimentosEnEspanol()
    {
        using var db = CrearContexto();
        var cargador = new CargadorCatalogoUsda(db);

        string json = CargadorCatalogoUsda.LeerRecursoEmbebido();
        var resultado = await cargador.CargarDesdeJsonAsync(json);

        Assert.True(resultado.Exito);
        List<Alimento> alimentos = await db.Set<Alimento>().ToListAsync();
        Assert.InRange(alimentos.Count, 300, 400);
        Assert.DoesNotContain(alimentos, a => a.UsuarioCreadorId != null);

        HashSet<string> nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Assert.All(alimentos, a =>
        {
            Assert.False(string.IsNullOrWhiteSpace(a.Nombre));
            Assert.True(nombres.Add(a.Nombre), $"Nombre duplicado: {a.Nombre}");
            Assert.True(a.CaloriasPor100g >= 0 && a.ProteinaPor100g >= 0 &&
                        a.CarbohidratosPor100g >= 0 && a.GrasasPor100g >= 0);
        });

        Assert.Contains(alimentos, a => a.Nombre == "Mangú");
        Assert.Contains(alimentos, a => a.Nombre == "Sancocho dominicano");
        Assert.Contains(alimentos, a => a.Nombre == "Tostones");
    }
}
