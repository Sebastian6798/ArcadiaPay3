namespace Mobile.Client.Models;

// Una línea del carrito: un producto en un color, con la cantidad elegida.
public record ItemCarrito(TipoHilo Tipo, string Nombre, string Color, string ColorHex, decimal PrecioUnitario, int Cantidad)
{
    public decimal Subtotal => PrecioUnitario * Cantidad;
}
