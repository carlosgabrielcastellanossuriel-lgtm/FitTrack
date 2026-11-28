using FitTrack.Core.Auditoria;
using FitTrack.Core.Correos;
using FitTrack.Core.Datos;
using FitTrack.Core.Documentos;
using FitTrack.Core.Notificaciones;
using FitTrack.Core.Permisos;
using FitTrack.Core.Usuarios;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FitTrack.Tests;

// Pruebas de auditoría (RF-AUD-01 a RF-AUD-07 y RD-12): en memoria, sin levantar la
// aplicación, con fases Preparar/Actuar/Verificar y sin depender unas de otras.
public class AuditoriaTests
{
    // Crea un ContextoBD con base de datos en memoria y un nombre único por llamada.
    // Así cada prueba es independiente y no comparten datos.
    private static ContextoBD CrearContexto()
    {
        var options = new DbContextOptionsBuilder<ContextoBD>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ContextoBD(options);
    }

    private static ServicioAuditoria CrearServicioAuditoria(ContextoBD db)
        => new ServicioAuditoria(db);

    private static ServicioPermisos CrearServicioPermisos(ContextoBD db)
        => new ServicioPermisos(db, new ServicioNotificaciones(db, new ServicioColaCorreo(db)));

    private static ServicioContrasena CrearServicioContrasena(ContextoBD db)
        => new ServicioContrasena(db, new ServicioColaCorreo(db));

    private static ServicioAdministracion CrearServicioAdministracion(ContextoBD db)
        => new ServicioAdministracion(db, CrearServicioContrasena(db));

    private static ServicioDocumentos CrearServicioDocumentos(ContextoBD db)
        => new ServicioDocumentos(db);

    // Crea, guarda y devuelve un Usuario con el id, rol e estado activo indicados.
    private static Usuario CrearUsuario(ContextoBD db, int id, Rol rol, bool activo = true)
    {
        var usuario = new Usuario { Id = id, Correo = $"usuario{id}@test.com", Rol = rol, Activo = activo };
        db.Usuarios.Add(usuario);
        db.SaveChanges();
        return usuario;
    }

    // Crea, guarda y devuelve una SolicitudPermiso para el solicitante indicado.
    private static SolicitudPermiso CrearSolicitud(ContextoBD db, int solicitanteId, EstadoSolicitud estado)
    {
        var solicitud = new SolicitudPermiso
        {
            SolicitanteId = solicitanteId,
            Permiso = Permiso.ExportarDatos,
            Estado = estado,
            FechaCreacion = DateTime.UtcNow
        };
        db.SolicitudesPermiso.Add(solicitud);
        db.SaveChanges();
        return solicitud;
    }

    // RF-AUD-01: un Estándar no consulta el historial de auditoría; solo el Administrador.
    [Fact]
    public async Task RF_AUD_01_Estandar_NoConsultaElHistorial()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioAuditoria(db);
        var estandar = CrearUsuario(db, 1, Rol.Estandar);

        // Actuar
        List<RegistroAuditoria>? registros = await servicio.ConsultarAsync(estandar, null, null, null, null);

        // Verificar
        Assert.Null(registros);
    }

    // RF-AUD-02: aprobar una solicitud registra quién resolvió, sobre qué registro,
    // el estado anterior y el nuevo, en el historial de auditoría.
    [Fact]
    public async Task RF_AUD_02_AprobarSolicitud_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioPermisos(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var solicitante = CrearUsuario(db, 2, Rol.Estandar);
        var solicitud = CrearSolicitud(db, solicitante.Id, EstadoSolicitud.Pendiente);

        // Actuar
        var resultado = await servicio.AprobarAsync(solicitud.Id, admin);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "AprobarSolicitud");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(admin.Id, registro.UsuarioId);
        Assert.Equal("SolicitudPermiso", registro.Entidad);
        Assert.Equal(solicitud.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("Pendiente", registro.ValorAnterior);
        Assert.Equal("Aplicada", registro.ValorNuevo);
    }

    // RF-AUD-03: rechazar una solicitud registra el estado anterior y el nuevo (Rechazada).
    [Fact]
    public async Task RF_AUD_03_RechazarSolicitud_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioPermisos(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var solicitante = CrearUsuario(db, 2, Rol.Estandar);
        var solicitud = CrearSolicitud(db, solicitante.Id, EstadoSolicitud.Pendiente);
        string motivo = "No cumple los requisitos";

        // Actuar
        var resultado = await servicio.RechazarAsync(solicitud.Id, admin, motivo);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "RechazarSolicitud");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(admin.Id, registro.UsuarioId);
        Assert.Equal("SolicitudPermiso", registro.Entidad);
        Assert.Equal(solicitud.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("Pendiente", registro.ValorAnterior);
        Assert.Equal("Rechazada", registro.ValorNuevo);
    }

    // RF-AUD-03: subir un documento registra que no existía "(ninguno)" y el nombre del nuevo.
    [Fact]
    public async Task RF_AUD_03_SubirDocumento_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioDocumentos(db);
        servicio.Carpeta = Path.Combine(Path.GetTempPath(), $"FitTrackAuditoriaTests_{Guid.NewGuid()}");
        var usuario = CrearUsuario(db, 2, Rol.Estandar);

        using var contenido = new MemoryStream(new byte[] { 1, 2, 3 });
        var resultado = await servicio.SubirAsync(usuario, "plan.pdf", "application/pdf", contenido, 3);

        // Verificar
        Assert.True(resultado.Exito);
        var documento = await db.Documentos.AsNoTracking().SingleAsync();
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "SubirDocumento");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(usuario.Id, registro.UsuarioId);
        Assert.Equal("Documento", registro.Entidad);
        Assert.Equal(documento.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("(ninguno)", registro.ValorAnterior);
        Assert.Equal("plan.pdf", registro.ValorNuevo);
    }

    // RF-AUD-03: el borrado lógico de un documento registra el valor anterior (False) y el nuevo (True).
    [Fact]
    public async Task RF_AUD_03_EliminarDocumento_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioDocumentos(db);
        var usuario = CrearUsuario(db, 2, Rol.Estandar);
        var documento = new Documento
        {
            Nombre = "plan.pdf",
            Tipo = "application/pdf",
            Tamano = 3,
            UsuarioId = usuario.Id,
            NombreGuardado = "nombre-guardado"
        };
        db.Documentos.Add(documento);
        await db.SaveChangesAsync();

        // Actuar
        var resultado = await servicio.EliminarAsync(usuario, documento.Id);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "EliminarDocumento");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(usuario.Id, registro.UsuarioId);
        Assert.Equal("Documento", registro.Entidad);
        Assert.Equal(documento.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("False", registro.ValorAnterior);
        Assert.Equal("True", registro.ValorNuevo);
    }

    // RF-AUD-04: cambiar el rol de un usuario registra el rol anterior y el nuevo.
    [Fact]
    public async Task RF_AUD_04_CambiarRol_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioAdministracion(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var usuario = CrearUsuario(db, 2, Rol.Estandar);
        var rolNuevo = Rol.Administrador;

        // Actuar
        var resultado = await servicio.CambiarRolAsync(usuario.Id, rolNuevo, admin);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "CambiarRol");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(admin.Id, registro.UsuarioId);
        Assert.Equal("Usuario", registro.Entidad);
        Assert.Equal(usuario.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("Estandar", registro.ValorAnterior);
        Assert.Equal("Administrador", registro.ValorNuevo);
    }

    // RF-AUD-04: desactivar un usuario registra el estado anterior (Activo = True) y el nuevo (Activo = False).
    [Fact]
    public async Task RF_AUD_04_DesactivarUsuario_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioAdministracion(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var usuario = CrearUsuario(db, 2, Rol.Estandar, activo: true);

        // Actuar
        var resultado = await servicio.CambiarEstadoAsync(usuario.Id, activo: false, admin);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "DesactivarUsuario");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(admin.Id, registro.UsuarioId);
        Assert.Equal("Usuario", registro.Entidad);
        Assert.Equal(usuario.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("Activo = True", registro.ValorAnterior);
        Assert.Equal("Activo = False", registro.ValorNuevo);
    }

    // RF-AUD-04: reactivar un usuario registra el estado anterior (Activo = False) y el nuevo (Activo = True).
    [Fact]
    public async Task RF_AUD_04_ReactivarUsuario_RegistraAuditoriaConAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioAdministracion(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var usuario = CrearUsuario(db, 2, Rol.Estandar, activo: false);

        // Actuar
        var resultado = await servicio.CambiarEstadoAsync(usuario.Id, activo: true, admin);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "ReactivarUsuario");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(admin.Id, registro.UsuarioId);
        Assert.Equal("Usuario", registro.Entidad);
        Assert.Equal(usuario.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("Activo = False", registro.ValorAnterior);
        Assert.Equal("Activo = True", registro.ValorNuevo);
    }

    // RF-AUD-05: el restablecimiento de contraseña propio registra ambos valores como "[oculto]".
    [Fact]
    public async Task RF_AUD_05_RestablecerContrasenaPropio_RegistraAuditoriaConValorAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioContrasena(db);
        var usuario = CrearUsuario(db, 2, Rol.Estandar);
        db.TokensRecuperacion.Add(new TokenRecuperacion
        {
            UsuarioId = usuario.Id,
            Codigo = "codigo-de-prueba",
            FechaVencimiento = DateTime.UtcNow.AddHours(1)
        });
        await db.SaveChangesAsync();

        // Actuar
        var resultado = await servicio.RestablecerAsync("codigo-de-prueba", "NuevaClave123");

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "RestablecerContrasenaPropio");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(usuario.Id, registro.UsuarioId);
        Assert.Equal("Usuario", registro.Entidad);
        Assert.Equal(usuario.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("[oculto]", registro.ValorAnterior);
        Assert.Equal("[oculto]", registro.ValorNuevo);
    }

    // RF-AUD-05: el restablecimiento forzado por un Administrador registra ambos valores como "[oculto]".
    [Fact]
    public async Task RF_AUD_05_RestablecerContrasenaForzado_RegistraAuditoriaConValorAnteriorYNuevo()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioAdministracion(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var usuario = CrearUsuario(db, 2, Rol.Estandar);

        // Actuar
        var resultado = await servicio.ForzarRestablecimientoAsync(usuario.Id, admin);

        // Verificar
        Assert.True(resultado.Exito);
        var registro = await db.RegistrosAuditoria.AsNoTracking().SingleAsync(r => r.Accion == "RestablecerContrasenaForzado");

        Assert.NotEqual(0, registro.Id);
        Assert.Equal(admin.Id, registro.UsuarioId);
        Assert.Equal("Usuario", registro.Entidad);
        Assert.Equal(usuario.Id, registro.EntidadId);
        Assert.NotEqual(default(DateTime), registro.Fecha);
        Assert.Equal("[oculto]", registro.ValorAnterior);
        Assert.Equal("[oculto]", registro.ValorNuevo);
    }

    // RF-AUD-06: el Administrador filtra el historial por el usuario que actuó y por la entidad.
    [Fact]
    public async Task RF_AUD_06_Administrador_FiltraElHistorial()
    {
        // Preparar
        using var db = CrearContexto();
        var servicio = CrearServicioAuditoria(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var userA = CrearUsuario(db, 2, Rol.Estandar);
        var userB = CrearUsuario(db, 3, Rol.Estandar);

        Auditoria.Registrar(db, userA.Id, "SubirDocumento", "Documento", 10, "(ninguno)", "plan.pdf");
        Auditoria.Registrar(db, userB.Id, "SubirDocumento", "Documento", 11, "(ninguno)", "dieta.pdf");
        await db.SaveChangesAsync();

        // Actuar
        List<RegistroAuditoria>? registros = await servicio.ConsultarAsync(admin, userA.Id, "Documento", null, null);

        // Verificar
        Assert.NotNull(registros);
        var filtrados = registros!;
        var registro = filtrados.First();
        Assert.Equal(userA.Id, registro.UsuarioId);
        Assert.Equal("SubirDocumento", registro.Accion);
        Assert.Equal("Documento", registro.Entidad);
        Assert.Equal(10, registro.EntidadId);
        Assert.Equal("plan.pdf", registro.ValorNuevo);
    }

    // RF-AUD-07: no existe ninguna operación que edite o borre registros del historial;
    // registrar un evento nuevo solo agrega una entrada nueva a las que ya existían.
    [Fact]
    public async Task RF_AUD_07_NoExisteOperacionQueEditeONubleRegistrosDeAuditoria()
    {
        // Preparar
        using var db = CrearContexto();
        var servicioAuditoria = CrearServicioAuditoria(db);
        var servicioPermisos = CrearServicioPermisos(db);
        var admin = CrearUsuario(db, 1, Rol.Administrador);
        var estandar = CrearUsuario(db, 2, Rol.Estandar);
        var solicitudA = CrearSolicitud(db, estandar.Id, EstadoSolicitud.Pendiente);
        var solicitudB = CrearSolicitud(db, estandar.Id, EstadoSolicitud.Pendiente);

        // Actuar: dos operaciones auditadas sobre el historial.
        var aprobacion = await servicioPermisos.AprobarAsync(solicitudA.Id, admin);
        var rechazo = await servicioPermisos.RechazarAsync(solicitudB.Id, admin, "Motivo de prueba");

        // Verificar: ambas quedaron registradas y ninguno de los registros se editó ni borró.
        Assert.True(aprobacion.Exito);
        Assert.True(rechazo.Exito);

        var historial = await servicioAuditoria.ConsultarAsync(admin, null, null, null, null);
        Assert.NotNull(historial);
        Assert.Equal(2, historial!.Count);

        var registroAprobacion = historial.Single(r => r.Accion == "AprobarSolicitud");
        Assert.Equal(admin.Id, registroAprobacion.UsuarioId);
        Assert.Equal("SolicitudPermiso", registroAprobacion.Entidad);
        Assert.Equal(solicitudA.Id, registroAprobacion.EntidadId);
        Assert.Equal("Pendiente", registroAprobacion.ValorAnterior);
        Assert.Equal("Aplicada", registroAprobacion.ValorNuevo);

        var registroRechazo = historial.Single(r => r.Accion == "RechazarSolicitud");
        Assert.Equal(admin.Id, registroRechazo.UsuarioId);
        Assert.Equal("SolicitudPermiso", registroRechazo.Entidad);
        Assert.Equal(solicitudB.Id, registroRechazo.EntidadId);
        Assert.Equal("Pendiente", registroRechazo.ValorAnterior);
        Assert.Equal("Rechazada", registroRechazo.ValorNuevo);
    }
}
