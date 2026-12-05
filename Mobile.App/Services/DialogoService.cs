using Mobile.Client.Services;

namespace Mobile.App.Services
{
    // ─────────────────────────────────────────────────────────────────────────────
    // DialogoService: implementación REAL de IDialogoService (avisos con el Shell).
    // Si el aviso se pidió desde el menú lateral, el menú se cierra primero para que el aviso no quede detrás de él.
    // ─────────────────────────────────────────────────────────────────────────────
    public class DialogoService : IDialogoService
    {
        public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar)
        {
            if (Shell.Current is null)
                return Task.FromResult(false);

            return MainThread.InvokeOnMainThreadAsync(async () =>
            {
                Shell.Current.FlyoutIsPresented = false;
                return await Shell.Current.DisplayAlertAsync(titulo, mensaje, aceptar, cancelar);
            });
        }
    }
}
