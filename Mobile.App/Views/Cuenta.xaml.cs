using Mobile.Client.ViewModels;

namespace Mobile.App.Views;

// Sección "Cuenta". El botón "Cerrar sesión" usa NavegacionViewModel.CerrarSesionCommand (el mismo de la opción del
// menú lateral): confirma, cierra la sesión y vuelve al inicio de sesión. El ViewModel (único de la app) llega por el constructor.
public partial class Cuenta : ContentPage
{
    public Cuenta(NavegacionViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
