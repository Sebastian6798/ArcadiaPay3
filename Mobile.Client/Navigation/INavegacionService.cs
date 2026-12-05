namespace Mobile.Client.Navigation;

// ─────────────────────────────────────────────────────────────────────────────
// INavegacionService
//
// Contrato de navegación. El ViewModel (que vive en Mobile.Client y no conoce MAUI) pide "ve a esta ruta" a través
// de esta interfaz; quien sabe cómo hacerlo de verdad es Mobile.App/Services/NavegacionService (usa el Shell).
// Así el ViewModel se puede probar sin emulador, con una implementación falsa.
// ─────────────────────────────────────────────────────────────────────────────
public interface INavegacionService
{
    // Navega a una ruta del Shell (por ejemplo RutasApp.DestinoInicio = "//Inicio").
    Task GoToAsync(string ruta);

    // Vuelve a la pantalla anterior (la que está debajo en la pila): es el botón "Volver" de las subpantallas.
    Task GoBackAsync();
}
