using System.Runtime.CompilerServices;
using FitTrack.Core.Datos;
using FitTrack.Core.Usuarios;
using FitTrack.Negocio.Alimentos;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FitTrack.Tests;

public class AlimentoTests
{
    // Registra Alimento como tabla del contexto antes de que corran las pruebas.
    [ModuleInitializer]
    internal static void RegistrarEntidadesNegocio()
    {
        if (!ContextoBD.EntidadesNegocio.Contains(typeof(Alimento)))
            ContextoBD.EntidadesNegocio.Add(typeof(Alimento));
    }

    // Crea un ContextoBD en memoria único por prueba para mantenerlas aisladas.
    private static ContextoBD CrearContexto()
    {
        var options = new DbContextOptionsBuilder<ContextoBD>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ContextoBD(options);
    }

    private static Usuario CrearUsuario(ContextoBD db, int id)
    {
        var usuario = new Usuario { Id = id, Correo = $"usuario{id}@test.com", Rol = Rol.Estandar };
        db.Usuarios.Add(usuario);
        db.SaveChanges();
        return usuario;
    }

    [Fact]
    public async Task Listar_BuscarPorNombre_FiltraSinImportarMayusculas()
    {
        // Preparar
        using var db = CrearContexto();
        var usuario = CrearUsuario(db, 1);
        var servicio = new ServicioAlimento(db);

        await servicio.CrearAsync("Pollo a la plancha", 165, 31, 0, 3.6);
        await servicio.CrearAsync("Arroz blanco", 130, 2.7, 28, 0.3);
        await servicio.CrearAsync("PECHUGA DE POLLO", 120, 26, 0, 1.5);
        await servicio.CrearAsync("Manzana", 52, 0.3, 14, 0.2);

        // Actuar
        List<Alimento> resultado = await servicio.ListarAsync(usuario.Id, "  poLLo ");

        // Verificar
        Assert.Equal(2, resultado.Count);
        Assert.Equal("PECHUGA DE POLLO", resultado[0].Nombre);
        Assert.Equal("Pollo a la plancha", resultado[1].Nombre);
    }

    [Fact]
    public async Task Listar_RespetaElLimite()
    {
        // Preparar
        using var db = CrearContexto();
        var usuario = CrearUsuario(db, 1);
        var servicio = new ServicioAlimento(db);

        for (int i = 1; i <= 55; i++)
            await servicio.CrearAsync($"Alimento {i:D2}", 100, 10, 10, 2);

        // Actuar
        List<Alimento> conLimiteDefault = await servicio.ListarAsync(usuario.Id);
        List<Alimento> conLimitePersonalizado = await servicio.ListarAsync(usuario.Id, limite: 3);

        // Verificar
        Assert.Equal(50, conLimiteDefault.Count);
        Assert.Equal(3, conLimitePersonalizado.Count);
    }

    [Fact]
    public async Task Listar_NoDevuelveAlimentosPropiosDeOtroUsuario()
    {
        // Preparar
        using var db = CrearContexto();
        var usuario1 = CrearUsuario(db, 1);
        var usuario2 = CrearUsuario(db, 2);
        var servicio = new ServicioAlimento(db);

        await servicio.CrearAsync("Avena básica", 389, 16.9, 66.3, 6.9);
        await servicio.CrearAsync("Avena de usuario 1", 380, 15, 65, 7, usuario1.Id);
        await servicio.CrearAsync("Avena de usuario 2", 390, 14, 64, 8, usuario2.Id);

        // Actuar
        List<Alimento> resultado = await servicio.ListarAsync(usuario1.Id, "avena");

        // Verificar
        Assert.Equal(2, resultado.Count);
        Assert.Contains(resultado, a => a.Nombre == "Avena de usuario 1");
        Assert.Contains(resultado, a => a.Nombre == "Avena básica");
        Assert.DoesNotContain(resultado, a => a.Nombre == "Avena de usuario 2");
    }

    [Fact]
    public async Task Listar_OrdenaPrimeroLosPropiosYLuegoPorNombre()
    {
        // Preparar
        using var db = CrearContexto();
        var usuario = CrearUsuario(db, 1);
        var servicio = new ServicioAlimento(db);

        await servicio.CrearAsync("Zanahoria", 41, 0.9, 9.6, 0.2);
        await servicio.CrearAsync("Arroz", 130, 2.7, 28, 0.3);
        await servicio.CrearAsync("Pollo casero", 165, 31, 0, 3.6, usuario.Id);
        await servicio.CrearAsync("Batido", 120, 20, 8, 1, usuario.Id);

        // Actuar
        List<Alimento> resultado = await servicio.ListarAsync(usuario.Id);

        // Verificar
        Assert.Equal(
            new[] { "Batido", "Pollo casero", "Arroz", "Zanahoria" },
            resultado.Select(a => a.Nombre).ToArray());
    }

    [Fact]
    public async Task Listar_BusquedaVacia_DevuelveLoMismoQueSinBuscar()
    {
        // Preparar
        using var db = CrearContexto();
        var usuario = CrearUsuario(db, 1);
        var servicio = new ServicioAlimento(db);

        for (int i = 1; i <= 55; i++)
            await servicio.CrearAsync($"Alimento {i:D2}", 100, 10, 10, 2);

        // Actuar
        List<Alimento> sinBuscar = await servicio.ListarAsync(usuario.Id);
        List<Alimento> conEspacios = await servicio.ListarAsync(usuario.Id, "   ");

        // Verificar
        Assert.Equal(50, sinBuscar.Count);
        Assert.Equal(50, conEspacios.Count);
        Assert.Equal(sinBuscar.Select(a => a.Id), conEspacios.Select(a => a.Id));
    }
}
