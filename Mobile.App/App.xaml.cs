using Microsoft.Extensions.DependencyInjection;
using Mobile.Client.Navigation;
using Mobile.Client.Services;

namespace Mobile.App
{
    public partial class App : Application
    {
        private readonly IServiceProvider _servicios;

        // El contenedor de dependencias entrega el IServiceProvider: de ahí se toman el AppShell y el servicio de navegación.
        public App(IServiceProvider servicios)
        {
            InitializeComponent();
            _servicios = servicios;

            // Si el refresh token venció o fue revocado (7 días sin usar la app, cuenta desactivada, "cerrar todas"),
            // la sesión terminó: se vuelve al inicio de sesión.
            _servicios.GetRequiredService<IServicioAutenticacion>().SesionExpirada += () => MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (Shell.Current is null) return;
                await _servicios.GetRequiredService<INavegacionService>().GoToAsync(RutasApp.DestinoIniciarSesion);
                await Shell.Current.DisplayAlertAsync("Sesión vencida", "Inicia sesión de nuevo.", "OK");
            });
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // El AppShell lo crea el contenedor (está registrado en MauiProgram) con sus dependencias ya resueltas.
            return new Window(_servicios.GetRequiredService<AppShell>());
        }
    }
}
