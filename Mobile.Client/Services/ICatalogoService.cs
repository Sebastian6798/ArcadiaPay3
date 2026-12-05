using Mobile.Client.Models;

namespace Mobile.Client.Services;

// De dónde salen los productos del catálogo. Hoy: CatalogoTemporalService (datos de prueba en memoria, sin backend).
// Cuando exista la API bastará otra clase que implemente esto y cambiar el registro en MauiProgram.cs.
public interface ICatalogoService
{
    IReadOnlyList<Hilo> ObtenerHilos();
    Hilo ObtenerHilo(TipoHilo tipo);
}
