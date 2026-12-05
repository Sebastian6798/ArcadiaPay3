using Mobile.Client.ViewModels;

namespace Mobile.App.Views;

// Detalle de un hilo. Llega por la ruta "DetalleHilo?tipo=Coser|Tejer|Cono": Shell entrega el valor a la propiedad Tipo
// (QueryProperty) y esta se lo pasa al ViewModel, que carga el producto. El botón "Volver" regresa a las 3 secciones.
[QueryProperty(nameof(Tipo), "tipo")]
public partial class DetalleHilo : ContentPage
{
    private readonly DetalleHiloViewModel _vm;
    private string? _tipo;

    public DetalleHilo(DetalleHiloViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    public string? Tipo
    {
        get => _tipo;
        set
        {
            _tipo = value;
            _vm.Cargar(value);
        }
    }
}
