namespace FitTrack.Core.Configuracion;

// Carga las variables de un archivo .env local sin sobrescribir las que ya existen en el entorno.
public static class ArchivoEnv
{
    // Si se indica una ruta, se usa esa; si no, se busca .env desde la carpeta actual hacia arriba.
    public static void Cargar(string? ruta = null)
    {
        string? archivo = ruta ?? BuscarArchivo();
        if (archivo == null || !File.Exists(archivo))
            return;

        try
        {
            foreach (string linea in File.ReadAllLines(archivo))
            {
                string texto = linea.Trim();
                if (texto.Length == 0 || texto.StartsWith('#'))
                    continue;

                int separador = texto.IndexOf('=');
                if (separador <= 0)
                    continue;

                string clave = texto[..separador].Trim();
                string valor = texto[(separador + 1)..].Trim();
                if (clave.Length == 0)
                    continue;

                // Quita las comillas que envuelven el valor, si las hay.
                if (valor.Length >= 2 &&
                    ((valor[0] == '"' && valor[^1] == '"') || (valor[0] == '\'' && valor[^1] == '\'')))
                {
                    valor = valor[1..^1];
                }

                // Lo que ya está definido en el entorno tiene prioridad.
                if (Environment.GetEnvironmentVariable(clave) == null)
                    Environment.SetEnvironmentVariable(clave, valor);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si el archivo no se puede leer, la aplicación sigue con las variables que ya tenga.
        }
    }

    // Busca .env en la carpeta actual y en la de la aplicación, subiendo hasta seis niveles.
    private static string? BuscarArchivo()
    {
        foreach (string inicio in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            DirectoryInfo? carpeta = new DirectoryInfo(inicio);
            for (int nivel = 0; nivel < 6 && carpeta != null; nivel++)
            {
                string candidato = Path.Combine(carpeta.FullName, ".env");
                if (File.Exists(candidato))
                    return candidato;

                carpeta = carpeta.Parent;
            }
        }

        return null;
    }
}
