using Mobile.App.Services;
using Mobile.App.Views;
using Mobile.Client.Navigation;
using Mobile.Client.ViewModels;

namespace Mobile.App
{
    public partial class AppShell : Shell
    {
        // El contenedor de dependencias (MauiProgram) entrega el ViewModel de navegación (único para toda la app) y el
        // contenedor (para la precarga de Registro); el AppShell no crea nada con "new".
        public AppShell(NavegacionViewModel navegacion, IServiceProvider servicios)
        {
            InitializeComponent();

            // SUBPANTALLAS DEL CATÁLOGO: no están en el XAML porque no son opciones del menú lateral. Registrarlas con su ruta
            // permite navegar a ellas con GoToAsync (se apilan sobre Catálogo y el Shell muestra la flecha de volver).
            Routing.RegisterRoute(RutasApp.CatalogoHilos, typeof(CatalogoHilos));
            Routing.RegisterRoute(RutasApp.DetalleHilo, typeof(DetalleHilo));

            // PRECARGA DE REGISTRO: para la ruta Registro, Shell usa la pantalla que IniciarSesion ya fue construyendo
            // en segundo plano (ver Services/PrecargaPantallas.cs), en vez de crearla en el momento del toque.
            // Si no se encontrara, queda el ContentTemplate del XAML y todo funciona igual (solo que más lento).
            PrecargaPantallas.Configurar(servicios);
            foreach (var item in Items)
                foreach (var seccion in item.Items)
                    foreach (var contenido in seccion.Items)
                        if (contenido.Route == RutasApp.Registro)
                            contenido.ContentTemplate = new DataTemplate(() => PrecargaPantallas.Registro);

            // MENÚ LATERAL: la opción "Cerrar sesión" usa el comando del ViewModel (la lógica vive en un solo lugar y
            // la comparte con el botón de la sección Cuenta). El pie muestra la versión instalada de la app.
            OpcionCerrarSesion.Command = navegacion.CerrarSesionCommand;
            EtiquetaVersion.Text = $"ArcadiaPay · v{AppInfo.VersionString}";

            // Cada vez que cambia la ruta se le avisa al ViewModel, para que su pestaña actual (TabActual) coincida
            // con la real aunque el usuario haya elegido una opción del menú lateral (esa navegación no pasa por sus comandos).
            Navigated += (s, e) => navegacion.SincronizarConRuta(e.Current?.Location?.OriginalString);
        }
    }
}
