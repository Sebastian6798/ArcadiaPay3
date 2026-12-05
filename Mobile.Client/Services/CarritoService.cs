using Mobile.Client.Models;

namespace Mobile.Client.Services;

public class CarritoService : ICarritoService
{
    private readonly List<ItemCarrito> _items = new();

    public event Action? Cambio;

    // Se devuelve una copia: nadie de afuera puede modificar la lista por su cuenta.
    public IReadOnlyList<ItemCarrito> Items => _items.ToArray();

    public int CantidadTotal => _items.Sum(i => i.Cantidad);

    public decimal Total => _items.Sum(i => i.Subtotal);

    public int CantidadDe(TipoHilo tipo, string color) =>
        _items.Where(i => i.Tipo == tipo && i.Color == color).Sum(i => i.Cantidad);

    public void Agregar(ItemCarrito item)
    {
        if (item.Cantidad <= 0)
            return;

        int indice = _items.FindIndex(i => i.Tipo == item.Tipo && i.Color == item.Color);
        if (indice >= 0)
            _items[indice] = _items[indice] with { Cantidad = _items[indice].Cantidad + item.Cantidad };
        else
            _items.Add(item);

        Cambio?.Invoke();
    }
}
