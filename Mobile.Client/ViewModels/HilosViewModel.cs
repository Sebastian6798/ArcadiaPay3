using CommunityToolkit.Mvvm.Input;
using Mobile.Client.Models;
using Mobile.Client.Navigation;

namespace Mobile.Client.ViewModels;

// VIEWMODEL DE "HILOS": las 3 secciones (hilos de coser, hilos de tejer, conos). Al tocar una se abre su detalle.
public partial class HilosViewModel
{
    private readonly INavegacionService _navegacion;

    public HilosViewModel(INavegacionService navegacion) => _navegacion = navegacion;

    // Acepta un TipoHilo o su nombre en texto (viene del CommandParameter del XAML). Si no se reconoce no hace nada.
    [RelayCommand]
    private async Task AbrirSeccionAsync(object? seleccion)
    {
        TipoHilo tipo;

        if (seleccion is TipoHilo directo && Enum.IsDefined(directo))
            tipo = directo;
        else if (!RutasApp.TryObtenerTipoHilo(seleccion as string, out tipo))
            return;

        await _navegacion.GoToAsync(RutasApp.DestinoDetalleHilo(tipo));
    }

    // Botón "Volver": regresa al Catálogo.
    [RelayCommand]
    private Task VolverAsync() => _navegacion.GoBackAsync();
}
