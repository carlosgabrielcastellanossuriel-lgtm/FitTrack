using FitTrack.Core.Configuracion;
using Xunit;

namespace FitTrack.Tests;

public class ArchivoEnvTests
{
    // Carga una variable nueva e ignora comentarios y líneas vacías.
    [Fact]
    public void CargaVariablesNuevasEIgnoraComentarios()
    {
        string clave = "FITTRACK_TEST_" + Guid.NewGuid().ToString("N");
        string archivo = Path.GetTempFileName();

        try
        {
            File.WriteAllLines(archivo, new[]
            {
                "# comentario",
                "",
                $"{clave}=valor"
            });

            ArchivoEnv.Cargar(archivo);

            Assert.Equal("valor", Environment.GetEnvironmentVariable(clave));
        }
        finally
        {
            Environment.SetEnvironmentVariable(clave, null);
            File.Delete(archivo);
        }
    }

    // Una variable que ya existe en el entorno no se reemplaza por la del archivo.
    [Fact]
    public void NoSobrescribeVariablesExistentes()
    {
        string clave = "FITTRACK_TEST_" + Guid.NewGuid().ToString("N");
        string archivo = Path.GetTempFileName();

        try
        {
            Environment.SetEnvironmentVariable(clave, "original");
            File.WriteAllText(archivo, $"{clave}=nuevo");

            ArchivoEnv.Cargar(archivo);

            Assert.Equal("original", Environment.GetEnvironmentVariable(clave));
        }
        finally
        {
            Environment.SetEnvironmentVariable(clave, null);
            File.Delete(archivo);
        }
    }

    // Quita las comillas del valor y conserva los signos igual que van dentro.
    [Fact]
    public void QuitaComillasYConservaElSignoIgual()
    {
        string clave = "FITTRACK_TEST_" + Guid.NewGuid().ToString("N");
        string archivo = Path.GetTempFileName();

        try
        {
            File.WriteAllText(archivo, $"{clave}=\"valor con = y espacios\"");

            ArchivoEnv.Cargar(archivo);

            Assert.Equal("valor con = y espacios", Environment.GetEnvironmentVariable(clave));
        }
        finally
        {
            Environment.SetEnvironmentVariable(clave, null);
            File.Delete(archivo);
        }
    }

    // Si el archivo no existe, no se lanza ninguna excepción.
    [Fact]
    public void ArchivoInexistenteNoFalla()
    {
        string archivo = Path.Combine(
            Path.GetTempPath(),
            "fittrack-" + Guid.NewGuid().ToString("N") + ".env");

        ArchivoEnv.Cargar(archivo);

        Assert.False(File.Exists(archivo));
    }
}
