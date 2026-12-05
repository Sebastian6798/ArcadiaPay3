using Mobile.Client.Models;

namespace Mobile.Client.Navigation;

// ─────────────────────────────────────────────────────────────────────────────
// RUTAS DE LA APP (un solo lugar; no hay "cadenas mágicas" repartidas por el código)
//
// • Los NOMBRES (IniciarSesion, Inicio...) son los Route="..." de AppShell.xaml. El XAML los toma de aquí con
//   {x:Static nav:Rutas.Inicio}, así la ruta del Shell y la que usa el código SIEMPRE coinciden.
// • Los DESTINOS (DestinoInicio = "//Inicio") son lo que se le pasa a GoToAsync. El prefijo "//" es una ruta
//   absoluta: reinicia la pila de navegación en vez de apilar pantallas.
// ─────────────────────────────────────────────────────────────────────────────
public static class RutasApp
{
    // ── Nombres de ruta (los mismos de AppShell.xaml) ──
    public const string IniciarSesion = "IniciarSesion";
    public const string Registro = "Registro";
    public const string VerificarCorreo = "VerificarCorreo";
    public const string OlvidoClave = "OlvidoClave";
    public const string CodigoRecuperacion = "CodigoRecuperacion";
    public const string NuevaClave = "NuevaClave";

    // Secciones principales (opciones del menú lateral).
    public const string Inicio = "Inicio";
    public const string Catalogo = "Catalogo";
    public const string Carrito = "Carrito";
    public const string Historial = "Historial";
    public const string Cuenta = "Cuenta";

    // Subpantallas del Catálogo (no son opciones del menú lateral; se registran en AppShell.xaml.cs con Routing.RegisterRoute).
    public const string CatalogoHilos = "CatalogoHilos";
    public const string DetalleHilo = "DetalleHilo";

    // ── Destinos absolutos para GoToAsync ──
    public const string DestinoIniciarSesion = "//" + IniciarSesion;
    public const string DestinoRegistro = "//" + Registro;
    public const string DestinoVerificarCorreo = "//" + VerificarCorreo;
    public const string DestinoOlvidoClave = "//" + OlvidoClave;
    public const string DestinoCodigoRecuperacion = "//" + CodigoRecuperacion;
    public const string DestinoNuevaClave = "//" + NuevaClave;

    public const string DestinoInicio = "//" + Inicio;
    public const string DestinoCatalogo = "//" + Catalogo;
    public const string DestinoCarrito = "//" + Carrito;
    public const string DestinoHistorial = "//" + Historial;
    public const string DestinoCuenta = "//" + Cuenta;

    // Destinos RELATIVOS (sin "//"): se apilan encima de Catálogo, así el Shell muestra la flecha de volver y el botón
    // atrás del teléfono regresa a la pantalla anterior.
    public const string DestinoCatalogoHilos = CatalogoHilos;
    public static string DestinoDetalleHilo(TipoHilo tipo) => $"{DetalleHilo}?tipo={tipo}";

    // Convierte el texto "Coser", "Tejer" o "Cono" (de la ruta o de un CommandParameter) en su TipoHilo.
    public static bool TryObtenerTipoHilo(string? texto, out TipoHilo tipo) =>
        Enum.TryParse<TipoHilo>(texto, true, out tipo) && Enum.IsDefined(tipo);

    // Convierte una pestaña en su destino. Es el ÚNICO lugar donde se hace esta conversión.
    // Si llegara un valor desconocido se usa Inicio como alternativa segura.
    public static string DeTab(TabPrincipal tab) => tab switch
    {
        TabPrincipal.Inicio => DestinoInicio,
        TabPrincipal.Catalogo => DestinoCatalogo,
        TabPrincipal.Carrito => DestinoCarrito,
        TabPrincipal.Historial => DestinoHistorial,
        TabPrincipal.Cuenta => DestinoCuenta,
        _ => DestinoInicio
    };

    // Camino inverso: a partir de la ruta actual del Shell ("//Carrito", "//IMPL_Carrito/Carrito"...) averigua qué
    // pestaña es. Devuelve false si la ruta no es una pestaña (por ejemplo, el inicio de sesión).
    public static bool TryObtenerTab(string? ruta, out TabPrincipal tab)
    {
        tab = TabPrincipal.Inicio;
        if (string.IsNullOrWhiteSpace(ruta))
            return false;

        // Se toma el último segmento de la ruta y se ignora una posible cadena de consulta (?...).
        var sinConsulta = ruta.Split('?')[0];
        var nombre = sinConsulta.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();

        switch (nombre)
        {
            case Inicio: tab = TabPrincipal.Inicio; return true;
            case Catalogo: tab = TabPrincipal.Catalogo; return true;
            case Carrito: tab = TabPrincipal.Carrito; return true;
            case Historial: tab = TabPrincipal.Historial; return true;
            case Cuenta: tab = TabPrincipal.Cuenta; return true;
            default: return false;
        }
    }
}
