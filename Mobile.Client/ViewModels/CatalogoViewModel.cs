using CommunityToolkit.Mvvm.Input;
using Mobile.Client.Navigation;

namespace Mobile.Client.ViewModels;

// VIEWMODEL DE LA PANTALLA CATÁLOGO: por ahora solo tiene el botón "Hilos", que abre las 3 secciones.
public partial class CatalogoViewModel
{
    private readonly INavegacionService _navegacion;

    public CatalogoViewModel(INavegacionService navegacion) => _navegacion = navegacion;

    [RelayCommand]
    private Task IrAHilosAsync() => _navegacion.GoToAsync(RutasApp.DestinoCatalogoHilos);
}
