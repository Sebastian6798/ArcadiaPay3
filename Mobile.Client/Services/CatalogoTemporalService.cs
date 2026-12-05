using Mobile.Client.Models;

namespace Mobile.Client.Services;

// ─────────────────────────────────────────────────────────────────────────────
// CATÁLOGO TEMPORAL (SIN BACKEND) · datos de prueba para probar las pantallas del catálogo.
// Precios alrededor de 1 $ por unidad. Para cambiar la foto de un producto: poner la imagen en
// Mobile.App/Resources/Images y escribir su nombre en el campo "imagen" (archivo en minúsculas, sin espacios).
// ─────────────────────────────────────────────────────────────────────────────
public class CatalogoTemporalService : ICatalogoService
{
    private static readonly IReadOnlyList<Hilo> Hilos = new List<Hilo>
    {
        new(TipoHilo.Coser, "Hilo de coser",
            "Hilo de poliéster resistente para coser a mano y a máquina.",
            "hilo_coser.png", 0.90m,
            new List<ColorHilo>
            {
                new("Blanco", "#FFFFFF", 40), new("Negro", "#1F2937", 35), new("Rojo", "#DC2626", 18),
                new("Azul", "#2563EB", 22), new("Verde", "#16A34A", 12), new("Amarillo", "#FACC15", 9)
            }),

        new(TipoHilo.Tejer, "Hilo de tejer",
            "Hilo suave de algodón para tejer a crochet o con palillos.",
            "hilo_tejer.png", 1.20m,
            new List<ColorHilo>
            {
                new("Crudo", "#F5E9D3", 30), new("Rosa", "#EC4899", 24), new("Turquesa", "#168B94", 16),
                new("Morado", "#7C3AED", 14), new("Naranja", "#F97316", 20), new("Vino", "#7A1F2B", 10)
            }),

        new(TipoHilo.Cono, "Hilo en cono",
            "Cono grande de hilo para máquina de coser y overlock.",
            "hilo_cono.png", 1.00m,
            new List<ColorHilo>
            {
                new("Blanco", "#FFFFFF", 25), new("Negro", "#1F2937", 25), new("Beige", "#D6B98C", 15),
                new("Gris", "#9CA3AF", 18), new("Azul marino", "#1E3A8A", 11), new("Rojo", "#DC2626", 8)
            })
    };

    public IReadOnlyList<Hilo> ObtenerHilos() => Hilos;

    public Hilo ObtenerHilo(TipoHilo tipo) => Hilos.First(h => h.Tipo == tipo);
}
