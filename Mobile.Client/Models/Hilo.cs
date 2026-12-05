namespace Mobile.Client.Models;

// Un color disponible de un hilo. Hex es el color en formato "#RRGGBB" (la pantalla lo convierte a color);
// Stock son las unidades que hay de ESE color.
public record ColorHilo(string Nombre, string Hex, int Stock);

// Un producto del catálogo de hilos.
//   Imagen          → nombre del archivo en Mobile.App/Resources/Images (hoy una ilustración de prueba; para poner la foto
//                     real basta guardar la imagen con el mismo nombre, o cambiar este texto por el de la foto nueva).
//   PrecioUnitario  → precio de UNA unidad en dólares.
public record Hilo(
    TipoHilo Tipo,
    string Nombre,
    string Descripcion,
    string Imagen,
    decimal PrecioUnitario,
    IReadOnlyList<ColorHilo> Colores);
