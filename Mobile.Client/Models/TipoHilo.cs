namespace Mobile.Client.Models;

// Las 3 secciones del catálogo de hilos. Se usa un enum (en vez de textos sueltos) para que el ViewModel trabaje con
// valores seguros; también viaja en la ruta ("DetalleHilo?tipo=Coser").
public enum TipoHilo
{
    Coser,
    Tejer,
    Cono
}
