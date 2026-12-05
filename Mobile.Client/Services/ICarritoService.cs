using Mobile.Client.Models;

namespace Mobile.Client.Services;

// El carrito de compras de la sesión (en memoria). Lo llena el detalle de cada producto con "Añadir al carrito";
// la sección Carrito podrá leerlo cuando se construya.
public interface ICarritoService
{
    IReadOnlyList<ItemCarrito> Items { get; }
    int CantidadTotal { get; }
    decimal Total { get; }
    event Action? Cambio;

    // Unidades de ese producto y color que ya están en el carrito (para no pasar del stock disponible).
    int CantidadDe(TipoHilo tipo, string color);

    // Agrega unidades. Si ya existe ese producto en ese color, suma a la línea existente.
    void Agregar(ItemCarrito item);
}
