using FitTrack.Core.Auditoria;
using FitTrack.Core.Configuracion;
using FitTrack.Core.Correos;
using FitTrack.Core.Datos;
using FitTrack.Core.Documentos;
using FitTrack.Core.Notificaciones;
using FitTrack.Core.Permisos;
using FitTrack.Core.Reportes;
using FitTrack.Core.Usuarios;
using FitTrack.Negocio.Alimentos;
using FitTrack.Negocio.Perfiles;
using FitTrack.Negocio.Resumenes;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using System.Text.Json.Serialization;

// Carga el .env de la raíz para que dotnet run use la misma configuración que docker compose.
ArchivoEnv.Cargar();

// Le dice al contexto que ResumenDiario (del proyecto Negocio) también es una tabla.
ContextoBD.EntidadesNegocio.Add(typeof(ResumenDiario));

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDbContext<ContextoBD>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ServicioColaCorreo>();
builder.Services.AddScoped<ServicioNotificaciones>();
builder.Services.AddScoped<ServicioRegistro>();
builder.Services.AddScoped<ServicioSesion>();
builder.Services.AddScoped<ServicioContrasena>();
builder.Services.AddScoped<ServicioAdministracion>();
builder.Services.AddScoped<ServicioPermisos>();
builder.Services.AddScoped<ServicioReportes>();
builder.Services.AddScoped<ServicioAuditoria>();
ContextoBD.EntidadesNegocio.Add(typeof(PerfilUsuario));// Le dice a EF que PerfilUsuario (del proyecto Negocio) también es una tabla.
ContextoBD.EntidadesNegocio.Add(typeof(Alimento));// Le dice a EF que Alimento (del proyecto Negocio) también es una tabla.
ContextoBD.EntidadesNegocio.Add(typeof(RegistroComida));// Le dice a EF que RegistroComida (del proyecto Negocio) también es una tabla.
builder.Services.AddScoped<ServicioPerfil>();
builder.Services.AddScoped<ServicioAlimento>();
builder.Services.AddScoped<CargadorCatalogoUsda>();
builder.Services.AddScoped<ServicioResumen>();
builder.Services.AddScoped<ServicioDocumentos>();

builder.Services.AddControllers();

// CORS: permite que el frontend (Vite en el puerto 5173) llame a la API.
// Acepta cualquier encabezado y cualquier método.
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("Frontend", politica =>
    {
        politica.WithOrigins("http://localhost:5173")
                .AllowAnyHeader()
                .AllowAnyMethod();
    });
});

                // SWAGGER

// Hace que los números se describan solo como números (no "número o texto").
// Así Swagger UI reconoce bien los campos de la ruta, como el {id}.
builder.Services.ConfigureHttpJsonOptions(opciones =>
{
    opciones.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

// Genera el documento que describe los endpoints.
// El "transformer" le agrega la opción de mandar un token Bearer,
// para poder probar en Swagger los endpoints que exigen sesión.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        // Declara que existe un esquema de seguridad llamado "Bearer".
        // Esto hace aparecer el botón "Authorize" en la página.
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer"
            }
        };

        // Lo aplica a todos los endpoints: si guardas el token una vez,
        // Swagger lo manda en cada petición.
        foreach (var operacion in document.Paths.Values.SelectMany(ruta => ruta.Operations!))
        {
            operacion.Value.Security ??= [];
            operacion.Value.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        }

        return Task.CompletedTask;
    });
});
var app = builder.Build();

// Crea el primer Administrador si existen las variables de entorno.
using (IServiceScope scope = app.Services.CreateScope())
{
    // Aplica las migraciones al arrancar para que nadie tenga que crear la base a mano.
    ContextoBD db = scope.ServiceProvider.GetRequiredService<ContextoBD>();
    db.Database.Migrate();
    ServicioAdministracion administracion = scope.ServiceProvider.GetRequiredService<ServicioAdministracion>();
    await administracion.CrearAdministradorInicialAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // La página de Swagger. Solo en modo Development.
    app.UseSwaggerUI(opciones =>
    {
        opciones.SwaggerEndpoint("/openapi/v1.json", "FitTrack v1");
    });
}

// CORS antes del manejador global de errores.
app.UseCors("Frontend");

// Manejador global de errores (RD-08).
// Envuelve toda petición: si algo lanza una excepción que nadie atrapó,
// el usuario recibe un mensaje genérico (500) y NUNCA la traza ni la consulta SQL.
// El detalle real solo se escribe en la consola del servidor, para quien administra.
app.Use(async (context, next) =>
{
    try
    {
        await next();   // continúa con el resto del proceso normal
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Error no controlado en {Ruta}", context.Request.Path);

        // Si la respuesta ya empezó a enviarse no se puede cambiar.
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { mensaje = "Ocurrió un error inesperado. Intenta de nuevo más tarde." });
        }
    }
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// El catálogo se carga cuando la Api ya está escuchando, para que el arranque no espere
// a insertar ~7,800 alimentos. Es idempotente: si ya existen, no inserta nada.
app.Lifetime.ApplicationStarted.Register(() =>
{
    _ = Task.Run(async () =>
    {
        using IServiceScope scope = app.Services.CreateScope();
        try
        {
            CargadorCatalogoUsda cargador = scope.ServiceProvider.GetRequiredService<CargadorCatalogoUsda>();
            string jsonCatalogo = CargadorCatalogoUsda.LeerRecursoEmbebido();
            Resultado resultadoCatalogo = await cargador.CargarDesdeJsonAsync(jsonCatalogo);
            Console.WriteLine(resultadoCatalogo.Mensaje);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"No se pudo cargar el catálogo USDA: {ex.Message}");
        }
    });
});

app.Run();