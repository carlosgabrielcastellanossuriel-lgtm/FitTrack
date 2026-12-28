using FitTrack.Core.Usuarios;
using FitTrack.Negocio.Perfiles;

namespace FitTrack.Negocio.Resumenes;

// Un resumen por usuario y por día: acumula lo consumido y guarda el estado del día.
public class ResumenDiario
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }    // de quién es el resumen (EF crea la relación con Usuarios)

    public DateOnly Fecha { get; set; }
    public double CaloriasAcumuladas { get; set; } = 0;
    public double ProteinasAcumuladas { get; set; } = 0;
    public double CarbohidratosAcumulados { get; set; } = 0;
    public double GrasasAcumuladas { get; set; } = 0;

    // El atributo de estado. Todo resumen nuevo nace En Progreso.
    public EstadoResumen EstadoActual { get; set; } = EstadoResumen.EnProgreso;

    // Registra una comida: suma sus valores y recalcula el estado del día.
    public bool RegistrarComida(double calorias, double proteinas, double carbohidratos, double grasas, PerfilUsuario perfil)
    {
        CaloriasAcumuladas += calorias;
        ProteinasAcumuladas += proteinas;
        CarbohidratosAcumulados += carbohidratos;
        GrasasAcumuladas += grasas;

        RecalcularEstado(perfil);

        // La comida quedó registrada.
        return true;
    }

    // Recalcula el estado según los acumulados actuales y las metas del perfil.
    public void RecalcularEstado(PerfilUsuario perfil)
    {
        // ¿Algún acumulado supera su meta del perfil?
        bool excede = CaloriasAcumuladas > perfil.CaloriasMeta || ProteinasAcumuladas > perfil.ProteinaMeta || CarbohidratosAcumulados > perfil.CarbohidratosMeta || GrasasAcumuladas > perfil.GrasasMeta;

        if (excede)
        {
            EstadoActual = EstadoResumen.Excedido;
            return;
        }

        // Si ya hay algo consumido está dentro de meta; si todo está en cero, sigue en progreso.
        bool hayConsumo = CaloriasAcumuladas > 0 || ProteinasAcumuladas > 0 || CarbohidratosAcumulados > 0 || GrasasAcumuladas > 0;
        EstadoActual = hayConsumo ? EstadoResumen.DentroDeMeta : EstadoResumen.EnProgreso;
    }
}
