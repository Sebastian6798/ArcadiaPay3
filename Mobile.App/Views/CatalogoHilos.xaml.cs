using Mobile.Client.ViewModels;

namespace Mobile.App.Views;

// Subpantalla del Catálogo: las 3 secciones de hilos (coser, tejer y cono). No es una opción del menú lateral: se abre con el
// botón "Hilos" de Catálogo (ruta registrada en AppShell.xaml.cs) y se vuelve con el botón "Volver".
public partial class CatalogoHilos : ContentPage
{
    public CatalogoHilos(HilosViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
