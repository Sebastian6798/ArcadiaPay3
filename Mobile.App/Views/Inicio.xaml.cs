using Mobile.Client.ViewModels;

namespace Mobile.App.Views;

// Sección "Inicio". Los mosaicos de "Accesos rápidos" navegan con NavegacionViewModel (el mismo de toda la app, que entrega
// el contenedor de dependencias), que se asigna como BindingContext. No hay lógica de navegación aquí.
public partial class Inicio : ContentPage
{
    public Inicio(NavegacionViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
