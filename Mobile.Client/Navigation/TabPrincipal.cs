namespace Mobile.Client.Navigation;

// Las 5 secciones principales de la app (opciones del menú lateral Flyout). Se usa un enum (en vez de textos sueltos) para que el ViewModel
// trabaje con valores seguros; la conversión a la ruta del Shell se hace en un único lugar: RutasApp.DeTab().
public enum TabPrincipal
{
    Inicio,
    Catalogo,
    Carrito,
    Historial,
    Cuenta
}
