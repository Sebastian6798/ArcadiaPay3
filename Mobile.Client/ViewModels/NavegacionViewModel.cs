using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mobile.Client.Navigation;
using Mobile.Client.Services;

namespace Mobile.Client.ViewModels;

// ─────────────────────────────────────────────────────────────────────────────
// VIEWMODEL DE NAVEGACIÓN
//
// Sabe a qué sección de la app ir y cuál es la pestaña actual. NO conoce MAUI ni el Shell: para navegar usa
// INavegacionService, para confirmar IDialogoService y para cerrar la sesión IServicioAutenticacion. Los dos llegan por el constructor (inyección de
// dependencias, se registran en MauiProgram.cs). Por eso vive en Mobile.Client y se puede probar sin emulador.
//
// MauiProgram lo registra como Singleton: hay UNA sola instancia para toda la app, que comparten IniciarSesion, Inicio,
// Cuenta y AppShell, así todos ven la misma pestaña actual.
//
// Usa CommunityToolkit.Mvvm: las clases "partial" con atributos generan el código repetitivo al compilar:
//   • [ObservableProperty] sobre el campo _tabActual   → crea la propiedad TabActual que avisa a la pantalla al cambiar.
//   • [RelayCommand] sobre IrAInicioAsync()             → crea el comando IrAInicioCommand (para enlazar a un botón).
//   • [RelayCommand] sobre SeleccionarTabAsync(object?) → crea el comando SeleccionarTabCommand.
//   • [RelayCommand] sobre CerrarSesionAsync()          → crea el comando CerrarSesionCommand (opción "Cerrar sesión" del menú
//                                                          lateral Flyout y botón de la sección Cuenta: la lógica vive solo aquí).
// ─────────────────────────────────────────────────────────────────────────────
public partial class NavegacionViewModel : ObservableObject
{
    private readonly INavegacionService _navegacion;
    private readonly IDialogoService _dialogo;
    private readonly IServicioAutenticacion _auth;

    // Los recibe por el constructor: el contenedor de MauiProgram los entrega ya creados.
    public NavegacionViewModel(INavegacionService navegacion, IDialogoService dialogo, IServicioAutenticacion auth)
    {
        _navegacion = navegacion;
        _dialogo = dialogo;
        _auth = auth;
    }

    // Pestaña actual. Se mantiene al día también cuando el usuario elige una opción del menú lateral (ver SincronizarConRuta).
    [ObservableProperty]
    private TabPrincipal _tabActual = TabPrincipal.Inicio;

    // Lo usa el botón "Ingresar" de la pantalla de inicio de sesión cuando el acceso fue correcto: lleva a Inicio.
    // Siempre navega (no aplica la regla de "misma pestaña"), porque al venir del login la pestaña visible no es Inicio
    // aunque TabActual ya valga Inicio de una sesión anterior.
    [RelayCommand]
    private async Task IrAInicioAsync()
    {
        TabActual = TabPrincipal.Inicio;
        await _navegacion.GoToAsync(RutasApp.DestinoInicio);
    }

    // Cambia de pestaña desde el código. Acepta un TabPrincipal o su nombre en texto (por si viene de un
    // CommandParameter del XAML). Si el valor no se reconoce usa Inicio. Si ya está en esa pestaña no navega de nuevo.
    [RelayCommand]
    private async Task SeleccionarTabAsync(object? seleccion)
    {
        var tab = ConvertirATab(seleccion);

        if (tab == TabActual)
            return;

        TabActual = tab;
        await _navegacion.GoToAsync(RutasApp.DeTab(tab));
    }

    // CERRAR SESIÓN (menú lateral y sección Cuenta).
    // 1) Pide confirmación. 2) Le avisa al servicio de autenticación que la sesión terminó.
    // 3) Vuelve al inicio de sesión con ruta absoluta "//": sale del menú principal (Flyout).
    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        bool confirmar = await _dialogo.ConfirmarAsync("Cerrar sesión", "¿Seguro que quieres salir?", "Sí, salir", "Cancelar");
        if (!confirmar)
            return;

        _auth.CerrarSesion();
        await _navegacion.GoToAsync(RutasApp.DestinoIniciarSesion);
    }

    // AppShell la llama cada vez que cambia la ruta, para que TabActual refleje la pestaña real aunque el usuario
    // haya elegido una opción del menú lateral directamente (esa navegación no pasa por los comandos).
    public void SincronizarConRuta(string? ruta)
    {
        if (RutasApp.TryObtenerTab(ruta, out var tab))
            TabActual = tab;
    }

    private static TabPrincipal ConvertirATab(object? valor) => valor switch
    {
        TabPrincipal tab when Enum.IsDefined(tab) => tab,
        string texto when Enum.TryParse<TabPrincipal>(texto, true, out var porNombre) && Enum.IsDefined(porNombre) => porNombre,
        _ => TabPrincipal.Inicio
    };
}
