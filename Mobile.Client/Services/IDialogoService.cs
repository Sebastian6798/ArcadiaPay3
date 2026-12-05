namespace Mobile.Client.Services;

// Avisos al usuario que necesita el ViewModel (por ahora, la confirmación de "Cerrar sesión").
// La implementación real está en Mobile.App/Services/DialogoService (usa DisplayAlertAsync del Shell).
public interface IDialogoService
{
    // Aviso con dos botones. Devuelve true si el usuario pulsó "aceptar".
    Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar);
}
