using Mobile.Client.ViewModels;

namespace Mobile.App.Views;

// Sección "Catálogo". Tiene el botón "Hilos" (CatalogoViewModel), que abre las 3 secciones de hilos; la barra superior y el menú
// lateral los maneja el Shell. El ViewModel llega por el constructor (lo entrega el contenedor de dependencias).
public partial class Catalogo : ContentPage
{
    public Catalogo(CatalogoViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
