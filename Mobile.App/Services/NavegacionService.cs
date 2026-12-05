using Mobile.Client.Navigation;

namespace Mobile.App.Services
{
    // ─────────────────────────────────────────────────────────────────────────────
    // NavegacionService: implementación REAL de INavegacionService (la que usa la app).
    //
    // Es el único lugar de la app que llama a Shell.Current.GoToAsync para navegar desde ViewModels y pantallas.
    // GoToAsync toca la interfaz, así que se ejecuta en el hilo principal (si ya estamos en él, corre directo).
    // ─────────────────────────────────────────────────────────────────────────────
    public class NavegacionService : INavegacionService
    {
        public async Task GoToAsync(string ruta)
        {
            if (Shell.Current is null)
                return;

            await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(ruta));
        }

        // ".." = una pantalla atrás en la pila del Shell (lo mismo que la flecha de la barra superior).
        public async Task GoBackAsync()
        {
            if (Shell.Current is null)
                return;

            await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));
        }
    }
}
