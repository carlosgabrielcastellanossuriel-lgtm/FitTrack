using System.Runtime.CompilerServices;
using FitTrack.Core.Correos;
using FitTrack.Core.Datos;
using FitTrack.Core.Notificaciones;
using FitTrack.Core.Usuarios;
using FitTrack.Negocio.Alimentos;
using FitTrack.Negocio.Perfiles;
using FitTrack.Negocio.Resumenes;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FitTrack.Tests;

public class ResumenDiarioTests
{
    private static ServicioResumen CrearServicioResumen(ContextoBD db)
        => new ServicioResumen(db, new ServicioNotificaciones(db, new ServicioColaCorreo(db)));

    // Registra las entidades de Negocio como tablas del contexto antes de que corran las pruebas.
    [ModuleInitializer]
    public static void RegistrarEntidadesNegocio()
    {
        ContextoBD.EntidadesNegocio.Add(typeof(Alimento));
        ContextoBD.EntidadesNegocio.Add(typeof(PerfilUsuario));
        ContextoBD.EntidadesNegocio.Add(typeof(ResumenDiario));
        ContextoBD.EntidadesNegocio.Add(typeof(RegistroComida));
    }

    // Crea un ContextoBD con base de datos en memoria y un nombre único por llamada.
    // Así cada prueba es independiente y no comparten datos.
    private static ContextoBD CrearContexto()
    {
        var options = new DbContextOptionsBuilder<ContextoBD>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ContextoBD(options);
    }

    // Crea, guarda y devuelve un Usuario con el id y rol indicados.
    private static Usuario CrearUsuario(ContextoBD db, int id, Rol rol)
    {
        var usuario = new Usuario { Id = id, Correo = $"usuario{id}@test.com", Rol = rol };
        db.Usuarios.Add(usuario);
        db.SaveChanges();
        return usuario;
    }

    [Fact]
    public void RegistrarComida_ConTotalSobreLaMeta_QuedaExcedido()
    {
        // Preparar
        ResumenDiario resumen = new ResumenDiario();
        resumen.EstadoActual = EstadoResumen.EnProgreso;

        PerfilUsuario perfil = new PerfilUsuario();
        perfil.CaloriasMeta = 2000;
        perfil.ProteinaMeta = 150;
        perfil.CarbohidratosMeta = 200;
        perfil.GrasasMeta = 70;

        // Actuar
        bool registrada = resumen.RegistrarComida(2500, 100, 150, 50, perfil);

        // Verificar
        Assert.True(registrada);
        Assert.Equal(EstadoResumen.Excedido, resumen.EstadoActual);
    }

    [Fact]
    public void RegistrarComida_DentroDeLaMeta_QuedaDentroDeMeta()
    {
        // Preparar
        ResumenDiario resumen = new ResumenDiario();
        resumen.EstadoActual = EstadoResumen.EnProgreso;

        PerfilUsuario perfil = new PerfilUsuario();
        perfil.CaloriasMeta = 2000;
        perfil.ProteinaMeta = 150;
        perfil.CarbohidratosMeta = 200;
        perfil.GrasasMeta = 70;

        // Actuar
        bool registrada = resumen.RegistrarComida(500, 30, 50, 20, perfil);

        // Verificar
        Assert.True(registrada);
        Assert.Equal(EstadoResumen.DentroDeMeta, resumen.EstadoActual);
    }

    [Fact]
    public async Task Promedio_DosResumenesEnRango_PromediaCalorias()
    {
        // Preparar
        ContextoBD db = CrearContexto();
        Usuario estandar = CrearUsuario(db, 1, Rol.Estandar);

        DateOnly hoy = DateOnly.FromDateTime(DateTime.Now);

        ResumenDiario dia1 = new ResumenDiario();
        dia1.UsuarioId = estandar.Id;
        dia1.Fecha = hoy;
        dia1.CaloriasAcumuladas = 2000;
        db.Set<ResumenDiario>().Add(dia1);

        ResumenDiario dia2 = new ResumenDiario();
        dia2.UsuarioId = estandar.Id;
        dia2.Fecha = hoy.AddDays(-1);
        dia2.CaloriasAcumuladas = 1000;
        db.Set<ResumenDiario>().Add(dia2);

        await db.SaveChangesAsync();

        ServicioResumen resumen = CrearServicioResumen(db);

        // Actuar
        PromedioPeriodo promedio = await resumen.PromedioAsync(estandar, 7);

        // Verificar
        Assert.Equal(2, promedio.DiasRegistrados);
        Assert.Equal(1500, promedio.Calorias);
    }

    [Fact]
    public async Task Promedio_ResumenFueraDelRango_NoCuenta()
    {
        // Preparar
        ContextoBD db = CrearContexto();
        Usuario estandar = CrearUsuario(db, 1, Rol.Estandar);

        DateOnly hoy = DateOnly.FromDateTime(DateTime.Now);

        // Dentro del rango de 7 días.
        ResumenDiario reciente = new ResumenDiario();
        reciente.UsuarioId = estandar.Id;
        reciente.Fecha = hoy;
        reciente.CaloriasAcumuladas = 1000;
        db.Set<ResumenDiario>().Add(reciente);

        // Más viejo que el rango (hace 10 días).
        ResumenDiario viejo = new ResumenDiario();
        viejo.UsuarioId = estandar.Id;
        viejo.Fecha = hoy.AddDays(-10);
        viejo.CaloriasAcumuladas = 5000;
        db.Set<ResumenDiario>().Add(viejo);

        await db.SaveChangesAsync();

        ServicioResumen resumen = CrearServicioResumen(db);

        // Actuar
        PromedioPeriodo promedio = await resumen.PromedioAsync(estandar, 7);

        // Verificar
        Assert.Equal(1, promedio.DiasRegistrados);
        Assert.Equal(1000, promedio.Calorias);
    }

    [Fact]
    public async Task Promedio_SinResumenes_DevuelveCeros()
    {
        // Preparar
        ContextoBD db = CrearContexto();
        Usuario estandar = CrearUsuario(db, 1, Rol.Estandar);

        ServicioResumen resumen = CrearServicioResumen(db);

        // Actuar
        PromedioPeriodo promedio = await resumen.PromedioAsync(estandar, 7);

        // Verificar
        Assert.Equal(0, promedio.DiasRegistrados);
        Assert.Equal(0, promedio.Calorias);
        Assert.Equal(0, promedio.Proteinas);
        Assert.Equal(0, promedio.Carbohidratos);
        Assert.Equal(0, promedio.Grasas);
    }

    [Fact]
    public async Task EliminarComida_RestaValoresYRecalculaEstado()
    {
        // Preparar
        ContextoBD db = CrearContexto();
        Usuario usuario = CrearUsuario(db, 1, Rol.Estandar);

        PerfilUsuario perfil = new PerfilUsuario();
        perfil.UsuarioId = usuario.Id;
        perfil.CaloriasMeta = 2000;
        perfil.ProteinaMeta = 150;
        perfil.CarbohidratosMeta = 200;
        perfil.GrasasMeta = 70;
        db.Set<PerfilUsuario>().Add(perfil);

        Alimento alimento = new Alimento();
        alimento.Nombre = "Arroz";
        alimento.CaloriasPor100g = 200;
        alimento.ProteinaPor100g = 5;
        alimento.CarbohidratosPor100g = 40;
        alimento.GrasasPor100g = 1;
        db.Set<Alimento>().Add(alimento);
        await db.SaveChangesAsync();

        ServicioResumen resumen = CrearServicioResumen(db);
        await resumen.RegistrarComidaAsync(usuario.Id, alimento.Id, 1200);

        RegistroComida registro = await db.Set<RegistroComida>().FirstAsync();

        // Actuar
        Resultado resultado = await resumen.EliminarComidaAsync(usuario.Id, registro.Id);

        // Verificar
        ResumenDiario diario = await db.Set<ResumenDiario>().FirstAsync();
        Assert.True(resultado.Exito);
        Assert.Equal(0, diario.CaloriasAcumuladas);
        Assert.Equal(EstadoResumen.EnProgreso, diario.EstadoActual);
        Assert.Empty(await db.Set<RegistroComida>().ToListAsync());
    }

    [Fact]
    public async Task EliminarComida_DeOtroUsuario_FallaYNoBorra()
    {
        // Preparar
        ContextoBD db = CrearContexto();
        Usuario dueno = CrearUsuario(db, 1, Rol.Estandar);
        Usuario otro = CrearUsuario(db, 2, Rol.Estandar);

        PerfilUsuario perfil = new PerfilUsuario();
        perfil.UsuarioId = dueno.Id;
        perfil.CaloriasMeta = 2000;
        perfil.ProteinaMeta = 150;
        perfil.CarbohidratosMeta = 200;
        perfil.GrasasMeta = 70;
        db.Set<PerfilUsuario>().Add(perfil);

        Alimento alimento = new Alimento();
        alimento.Nombre = "Arroz";
        alimento.CaloriasPor100g = 200;
        alimento.ProteinaPor100g = 5;
        alimento.CarbohidratosPor100g = 40;
        alimento.GrasasPor100g = 1;
        db.Set<Alimento>().Add(alimento);
        await db.SaveChangesAsync();

        ServicioResumen resumen = CrearServicioResumen(db);
        await resumen.RegistrarComidaAsync(dueno.Id, alimento.Id, 100);
        RegistroComida registro = await db.Set<RegistroComida>().FirstAsync();

        // Actuar
        Resultado resultado = await resumen.EliminarComidaAsync(otro.Id, registro.Id);

        // Verificar
        Assert.False(resultado.Exito);
        Assert.Single(await db.Set<RegistroComida>().ToListAsync());
    }

    [Fact]
    public async Task ObtenerDia_ConOtraFecha_DevuelveEseDia()
    {
        // Preparar
        ContextoBD db = CrearContexto();
        Usuario usuario = CrearUsuario(db, 1, Rol.Estandar);

        PerfilUsuario perfil = new PerfilUsuario();
        perfil.UsuarioId = usuario.Id;
        perfil.CaloriasMeta = 2000;
        perfil.ProteinaMeta = 150;
        perfil.CarbohidratosMeta = 200;
        perfil.GrasasMeta = 70;
        db.Set<PerfilUsuario>().Add(perfil);

        DateOnly ayer = DateOnly.FromDateTime(DateTime.Now).AddDays(-1);
        ResumenDiario diario = new ResumenDiario();
        diario.UsuarioId = usuario.Id;
        diario.Fecha = ayer;
        diario.CaloriasAcumuladas = 500;
        diario.EstadoActual = EstadoResumen.DentroDeMeta;
        db.Set<ResumenDiario>().Add(diario);
        await db.SaveChangesAsync();

        ServicioResumen resumen = CrearServicioResumen(db);

        // Actuar
        DatosDia? datos = await resumen.ObtenerHoyAsync(usuario.Id, ayer);

        // Verificar
        Assert.NotNull(datos);
        Assert.Equal(ayer, datos!.Resumen.Fecha);
        Assert.Equal(500, datos.Resumen.CaloriasAcumuladas);
    }
}
