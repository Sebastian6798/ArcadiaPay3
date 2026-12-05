using Mobile.Client.Navigation;
using Mobile.Client.Services;

namespace Mobile.Tests;

// Versiones falsas de los servicios de la app: anotan lo que se les pide para poder comprobarlo en las pruebas.
internal sealed class NavegacionFalsa : INavegacionService
{
    public List<string> Rutas { get; } = new();
    public int VecesAtras { get; private set; }

    public Task GoToAsync(string ruta) { Rutas.Add(ruta); return Task.CompletedTask; }
    public Task GoBackAsync() { VecesAtras++; return Task.CompletedTask; }
}

internal sealed class DialogoFalso : IDialogoService
{
    public bool Respuesta { get; set; }
    public string? UltimoTitulo { get; private set; }

    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar, string cancelar)
    {
        UltimoTitulo = titulo;
        return Task.FromResult(Respuesta);
    }
}
