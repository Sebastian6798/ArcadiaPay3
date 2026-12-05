using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mobile.Client.Models;
using Mobile.Client.Navigation;
using Mobile.Client.Services;

namespace Mobile.Client.ViewModels;

// ─────────────────────────────────────────────────────────────────────────────
// VIEWMODEL DEL DETALLE DE UN HILO
//
// Muestra la foto, el precio, los colores, las unidades disponibles y el botón "Añadir al carrito".
// La pantalla recibe el tipo por la ruta ("DetalleHilo?tipo=Coser") y llama a Cargar().
//
// Unidades disponibles = stock del color elegido − lo que ya está en el carrito. Así nunca se puede agregar más de lo que hay.
// ─────────────────────────────────────────────────────────────────────────────
public partial class DetalleHiloViewModel : ObservableObject
{
    private readonly INavegacionService _navegacion;
    private readonly ICatalogoService _catalogo;
    private readonly ICarritoService _carrito;
    private readonly IDialogoService _dialogo;

    public DetalleHiloViewModel(INavegacionService navegacion, ICatalogoService catalogo, ICarritoService carrito, IDialogoService dialogo)
    {
        _navegacion = navegacion;
        _catalogo = catalogo;
        _carrito = carrito;
        _dialogo = dialogo;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Nombre), nameof(Descripcion), nameof(Imagen), nameof(PrecioTexto))]
    private Hilo? _hilo;

    [ObservableProperty]
    private IReadOnlyList<ColorSeleccionable> _colores = Array.Empty<ColorSeleccionable>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorTexto))]
    private ColorSeleccionable? _colorSeleccionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalTexto), nameof(PuedeAgregar), nameof(PuedeAumentar), nameof(PuedeDisminuir))]
    private int _cantidad;

    // ── Textos y estados que lee la pantalla ──
    public string Nombre => Hilo?.Nombre ?? "";
    public string Descripcion => Hilo?.Descripcion ?? "";
    public string Imagen => Hilo?.Imagen ?? "";
    public string PrecioTexto => Hilo is null ? "" : $"{Moneda(Hilo.PrecioUnitario)} por unidad";
    public string ColorTexto => ColorSeleccionado is null ? "Elige un color" : $"Color: {ColorSeleccionado.Nombre}";
    public string TotalTexto => Hilo is null ? "" : $"Total: {Moneda(Hilo.PrecioUnitario * Cantidad)}";

    public int Disponibles => ColorSeleccionado is null ? 0 : DisponiblesDe(ColorSeleccionado);

    public string TextoStock => Disponibles switch
    {
        0 => "Agotado",
        1 => "1 unidad disponible",
        var n => $"{n} unidades disponibles"
    };

    public bool PuedeAgregar => Cantidad > 0 && Cantidad <= Disponibles;
    public bool PuedeAumentar => Cantidad < Disponibles;
    public bool PuedeDisminuir => Cantidad > 1;

    // La pantalla lo llama cuando llega el tipo por la ruta. Si el tipo no es válido no hace nada.
    public void Cargar(string? tipo)
    {
        if (!RutasApp.TryObtenerTipoHilo(tipo, out var tipoHilo))
            return;

        Hilo = _catalogo.ObtenerHilo(tipoHilo);
        Colores = Hilo.Colores.Select(c => new ColorSeleccionable(c, Seleccionar)).ToList();

        // Se parte del primer color que tenga unidades (o del primero, si todos estuvieran agotados).
        Seleccionar(Colores.FirstOrDefault(c => DisponiblesDe(c) > 0) ?? Colores.FirstOrDefault());
    }

    // Elige un color: resalta su círculo, actualiza las unidades disponibles y vuelve la cantidad a 1.
    private void Seleccionar(ColorSeleccionable? color)
    {
        foreach (var c in Colores)
            c.EstaSeleccionado = ReferenceEquals(c, color);

        ColorSeleccionado = color;
        Cantidad = Disponibles > 0 ? 1 : 0;
        RefrescarDisponibilidad();
    }

    [RelayCommand]
    private void Aumentar()
    {
        if (Cantidad < Disponibles)
            Cantidad++;
    }

    [RelayCommand]
    private void Disminuir()
    {
        if (Cantidad > 1)
            Cantidad--;
    }

    [RelayCommand]
    private async Task AgregarAlCarritoAsync()
    {
        if (Hilo is null || ColorSeleccionado is null || !PuedeAgregar)
            return;

        int agregadas = Cantidad;
        var color = ColorSeleccionado;

        _carrito.Agregar(new ItemCarrito(Hilo.Tipo, Hilo.Nombre, color.Nombre, color.Hex, Hilo.PrecioUnitario, agregadas));

        // Bajó el stock disponible: la cantidad vuelve a 1 (o a 0 si ya no queda nada).
        Cantidad = Disponibles > 0 ? 1 : 0;
        RefrescarDisponibilidad();

        string detalle = $"{agregadas} × {Hilo.Nombre} ({color.Nombre}) · {Moneda(Hilo.PrecioUnitario * agregadas)}";
        bool verCarrito = await _dialogo.ConfirmarAsync("Añadido al carrito", detalle, "Ver carrito", "Seguir comprando");

        if (verCarrito)
            await _navegacion.GoToAsync(RutasApp.DestinoCarrito);
    }

    // Botón "Volver": regresa a las 3 secciones de hilos.
    [RelayCommand]
    private Task VolverAsync() => _navegacion.GoBackAsync();

    private int DisponiblesDe(ColorSeleccionable color) =>
        Hilo is null ? 0 : Math.Max(0, color.Stock - _carrito.CantidadDe(Hilo.Tipo, color.Nombre));

    // Las unidades disponibles no son una propiedad generada: se avisa a mano a la pantalla cuando cambian.
    private void RefrescarDisponibilidad()
    {
        OnPropertyChanged(nameof(Disponibles));
        OnPropertyChanged(nameof(TextoStock));
        OnPropertyChanged(nameof(PuedeAgregar));
        OnPropertyChanged(nameof(PuedeAumentar));
        OnPropertyChanged(nameof(PuedeDisminuir));
        OnPropertyChanged(nameof(TotalTexto));
    }

    private static string Moneda(decimal valor) => "$" + valor.ToString("0.00", CultureInfo.InvariantCulture);
}
