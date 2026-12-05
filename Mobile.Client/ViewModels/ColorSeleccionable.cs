using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mobile.Client.Models;

namespace Mobile.Client.ViewModels;

// Un círculo de color del detalle: envuelve un ColorHilo y sabe si es el elegido (EstaSeleccionado resalta el borde).
// Al tocarlo se avisa al ViewModel del detalle por medio de "alSeleccionar".
public partial class ColorSeleccionable : ObservableObject
{
    private readonly Action<ColorSeleccionable> _alSeleccionar;

    public ColorSeleccionable(ColorHilo color, Action<ColorSeleccionable> alSeleccionar)
    {
        Color = color;
        _alSeleccionar = alSeleccionar;
    }

    public ColorHilo Color { get; }
    public string Nombre => Color.Nombre;
    public string Hex => Color.Hex;
    public int Stock => Color.Stock;

    [ObservableProperty]
    private bool _estaSeleccionado;

    [RelayCommand]
    private void Seleccionar() => _alSeleccionar(this);
}
