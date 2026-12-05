using Mobile.Client.Navigation;
using System.Net.Mail;
using Mobile.Client.Services;

namespace Mobile.App.Views;

// PASO 1 de recuperar contraseña: pide el correo y el backend envía un código de 6 dígitos.
// Siguiente pantalla: CodigoRecuperacion → NuevaClave.
public partial class OlvidoClave : ContentPage
{
    // Servicios que entrega el contenedor de dependencias (se registran en MauiProgram.cs).
    private readonly INavegacionService _navegacion;
    private readonly IServicioAutenticacion _auth;

    public OlvidoClave(INavegacionService navegacion, IServicioAutenticacion auth)
    {
        InitializeComponent();
        _navegacion = navegacion;
        _auth = auth;

        BotonEnviar.Clicked += async (s, e) => await EnviarCodigo();

        // "Volver a iniciar sesión" (botón de abajo) regresa al login (RutasApp.DestinoIniciarSesion es la ruta de AppShell.xaml).
        BotonIrLogin.Clicked += async (s, e) => await Atras();

        // Con el teclado abierto se oculta el logo grande (igual que en Iniciar sesión) para que quepa el formulario.
        // Se escucha mientras la pantalla está visible y se deja de escuchar al salir (Shell reutiliza las páginas).
        Appearing += (s, e) =>
        {
            TecladoEstado.Cambio += AjustarPorTeclado;
            AjustarPorTeclado(TecladoEstado.Visible);
        };
        Disappearing += (s, e) => TecladoEstado.Cambio -= AjustarPorTeclado;
    }

    // Muestra el logo cuando el teclado está cerrado y lo oculta cuando está abierto.
    private void AjustarPorTeclado(bool tecladoVisible) => ImagenLogo.IsVisible = !tecladoVisible;

    // BOTÓN ATRÁS DEL TELÉFONO (Android): hace lo mismo que "Volver a iniciar sesión".
    protected override bool OnBackButtonPressed()
    {
        _ = Atras();
        return true;
    }

    private async Task Atras()
    {
        CampoCorreo.Unfocus();   // cierra el teclado antes de salir
        await _navegacion.GoToAsync(RutasApp.DestinoIniciarSesion);
    }

    // Shell reutiliza la página: se limpia el campo cada vez que se entra.
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        CampoCorreo.Text = string.Empty;
    }

    private async Task EnviarCodigo()
    {
        string correo = CampoCorreo.Text?.Trim() ?? "";

        if (!MailAddress.TryCreate(correo, out _) || !correo.Contains('.'))
        {
            await DisplayAlertAsync("Correo no válido", "Escribe un correo válido.", "OK");
            return;
        }

        BotonEnviar.IsEnabled = false;
        try
        {
            // BACKEND: debe responder igual exista o no el correo (así no se revela quién tiene cuenta)
            // y limitar cuántas veces se puede pedir un código por correo/IP.
            var resultado = await _auth.SolicitarRecuperacionAsync(correo);

            if (!resultado.Exito)
            {
                await DisplayAlertAsync("No se pudo enviar", resultado.Mensaje, "OK");
                return;
            }

            await _navegacion.GoToAsync(RutasApp.DestinoCodigoRecuperacion);
        }
        finally
        {
            BotonEnviar.IsEnabled = true;
        }
    }
}
