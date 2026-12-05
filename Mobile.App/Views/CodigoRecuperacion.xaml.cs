using Mobile.Client.Navigation;
using Mobile.Client.Services;

namespace Mobile.App.Views;

// RECUPERAR CONTRASEÑA · PASO 2: el usuario escribe el código de 6 dígitos que llegó a su correo.
// Si el código es correcto (solo se comprueba, no se gasta), pasa a NuevaClave.
// MODO PRUEBA: con el servicio temporal no se envía ningún correo; el código se muestra aquí mismo.
public partial class CodigoRecuperacion : ContentPage
{
    // BACKEND: debe coincidir con la longitud del código que genere y envíe el backend.
    // Si el backend cambia a un código más largo o alfanumérico, hay que cambiar esto Y las casillas del XAML
    // (y el filtro "solo dígitos" de AlCambiarCodigo). El código debe expirar y tener límite de intentos
    // en el servidor; esta pantalla solo lo captura, no lo comprueba por sí misma.
    private const int LongitudCodigo = 6;

    private static readonly Brush BordeActivo = new SolidColorBrush(Color.FromArgb("#EC4899"));
    private static readonly Brush BordeNormal = new SolidColorBrush(Colors.Transparent);

    // Servicios que entrega el contenedor de dependencias (se registran en MauiProgram.cs).
    private readonly INavegacionService _navegacion;
    private readonly IServicioAutenticacion _auth;

    public CodigoRecuperacion(INavegacionService navegacion, IServicioAutenticacion auth)
    {
        InitializeComponent();
        _navegacion = navegacion;
        _auth = auth;

        CampoCodigo.TextChanged += (s, e) => AlCambiarCodigo(e.NewTextValue);
        BotonVerificar.Clicked += async (s, e) => await Verificar();
        BotonReenviar.Clicked += async (s, e) => await Reenviar();

        // Enlace de abajo: vuelve al paso anterior. "Iniciar sesión" (barra de arriba): al login.
        BotonAtras.Clicked += async (s, e) => await Atras();
        BotonIrLogin.Clicked += async (s, e) => await IrAlLogin();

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

    // BOTÓN ATRÁS DEL TELÉFONO (Android): hace lo mismo que el enlace de abajo.
    protected override bool OnBackButtonPressed()
    {
        _ = Atras();
        return true;
    }

    // Texto de arriba. En modo prueba (servicio temporal) agrega el código, porque no hay correo real que revisar.
    // Si el correo no tiene cuenta no hay código que mostrar (igual que el backend, que responde lo mismo).
    private void MostrarSubtitulo()
    {
        var texto = $"Te enviamos un código de {LongitudCodigo} dígitos a {_auth.CorreoRecuperacion}. Escríbelo para continuar.";

        if (_auth.CodigoSimuladoRecuperacion is { } codigo)
            texto += $"\n\nModo prueba (sin correo real): tu código es {codigo}";
        else if (_auth.EsModoPrueba)
            texto += "\n\nModo prueba: ese correo no tiene una cuenta verificada, por eso no se generó ningún código. " +
                     "Vuelve atrás y usa cliente@arcadia.test, o regístrate primero.";

        TextoSubtitulo.Text = texto;
    }

    // Shell reutiliza la página: se reinicia cada vez que se entra.
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        MostrarSubtitulo();
        CampoCodigo.Text = string.Empty;
        PintarCajas();
        CampoCodigo.Focus();   // abre el teclado numérico
    }

    // Enlace "Cambiar correo": vuelve a "Recuperar clave" para escribir otro correo.
    private async Task Atras()
    {
        CampoCodigo.Unfocus();   // cierra el teclado antes de salir
        await _navegacion.GoToAsync(RutasApp.DestinoOlvidoClave);
    }

    // "Iniciar sesión" (barra de arriba): vuelve al login.
    private async Task IrAlLogin()
    {
        CampoCodigo.Unfocus();
        await _navegacion.GoToAsync(RutasApp.DestinoIniciarSesion);
    }

    // Deja solo dígitos (por si pegan "123 456") y repinta las casillas.
    private void AlCambiarCodigo(string? texto)
    {
        string soloDigitos = new((texto ?? "").Where(char.IsDigit).ToArray());

        if (soloDigitos != texto)
        {
            CampoCodigo.Text = soloDigitos;   // vuelve a disparar este método ya limpio
            return;
        }

        PintarCajas();
    }

    // Cada casilla muestra su dígito; la que toca escribir se resalta en rosa.
    private void PintarCajas()
    {
        string codigo = CampoCodigo.Text ?? "";

        for (int i = 0; i < Cajas.Children.Count; i++)
        {
            if (Cajas.Children[i] is not Border caja || caja.Content is not Label digito)
                continue;

            digito.Text = i < codigo.Length ? codigo[i].ToString() : "";
            caja.Stroke = i == codigo.Length ? BordeActivo : BordeNormal;
        }
    }

    private async Task Verificar()
    {
        string codigo = CampoCodigo.Text ?? "";

        if (codigo.Length != LongitudCodigo)
        {
            await DisplayAlertAsync("Código incompleto", $"Escribe los {LongitudCodigo} dígitos.", "OK");
            return;
        }

        BotonVerificar.IsEnabled = false;
        try
        {
            // BACKEND: si responde error (código malo, vencido o demasiados intentos), el mensaje que
            // viene en "resultado.Mensaje" es lo que se muestra al usuario tal cual.
            var resultado = await _auth.ValidarCodigoRecuperacionAsync(codigo);

            if (!resultado.Exito)
            {
                await DisplayAlertAsync("Código incorrecto", resultado.Mensaje, "OK");
                return;
            }

            await _navegacion.GoToAsync(RutasApp.DestinoNuevaClave);
        }
        finally
        {
            BotonVerificar.IsEnabled = true;
        }
    }

    private async Task Reenviar()
    {
        BotonReenviar.IsEnabled = false;
        try
        {
            // BACKEND: debe limitar los reenvíos (espera mínima y tope por hora) y devolver un mensaje
            // claro si se pide demasiado pronto (p. ej. 429).
            var resultado = await _auth.ReenviarCodigoRecuperacionAsync();

            // Con el código nuevo ya emitido, se actualiza el texto de arriba (en modo prueba muestra el código).
            MostrarSubtitulo();

            await DisplayAlertAsync(
                resultado.Exito ? "Código enviado" : "No se pudo reenviar",
                resultado.Exito
                    ? (_auth.CodigoSimuladoRecuperacion is null
                        ? "Revisa tu correo, te enviamos un código nuevo."
                        : "Modo prueba: el código nuevo se muestra en la pantalla.")
                    : resultado.Mensaje,
                "OK");
        }
        finally
        {
            BotonReenviar.IsEnabled = true;
        }
    }
}
