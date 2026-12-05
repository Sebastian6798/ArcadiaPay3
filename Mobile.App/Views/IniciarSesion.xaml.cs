using Mobile.Client.Navigation;
using Mobile.Client.ViewModels;
using Mobile.App.Services;
using Mobile.Client.Services;

namespace Mobile.App.Views;

public partial class IniciarSesion : ContentPage
{
    // Colores del enlace: azul normal y azul más oscuro mientras reacciona al toque.
    private static readonly Color AzulNormal = Color.FromArgb("#1A73E8");
    private static readonly Color AzulPresionado = Color.FromArgb("#174EA6");

    // ViewModel de navegación: es uno solo para toda la app (lo entrega el contenedor de dependencias) y se asigna
    // como BindingContext. Es el que sabe llevar a la sección Inicio cuando el acceso es correcto.
    private readonly NavegacionViewModel _vm;

    // Servicio de navegación (INavegacionService): lo entrega el contenedor y es el que hace GoToAsync.
    private readonly INavegacionService _navegacion;

    // Servicio de autenticación (temporal o real, según MauiProgram.cs).
    private readonly IServicioAutenticacion _auth;

    public IniciarSesion(NavegacionViewModel vm, INavegacionService navegacion, IServicioAutenticacion auth)
    {
        InitializeComponent();
        _vm = vm;
        _navegacion = navegacion;
        _auth = auth;
        BindingContext = _vm;

        // Los botones se conectan por código (no en el XAML).
        BotonIngresar.Clicked += async (s, e) => await Ingresar();

        // "Registrarse" (arriba) lleva a la pantalla de registro.
        // RutasApp.DestinoRegistro es la ruta definida en AppShell.xaml.
        BotonIrRegistro.Clicked += async (s, e) => await _navegacion.GoToAsync(RutasApp.DestinoRegistro);

        // "¿Olvidaste tu contraseña?" inicia la recuperación por código.
        TocarOlvido.Tapped += async (s, e) => await AbrirOlvido();

        // ── LOGO COMPACTO CON EL TECLADO ──────────────────────────────────────────
        // FUNCIÓN: con el teclado abierto se oculta el logo de 220 px para que quepan los dos
        // campos y el botón "Ingresar" sin tener que desplazar la pantalla.
        // CÓMO: mientras la pantalla está visible (Appearing → Disappearing) se escucha el evento
        // TecladoEstado.Cambio. Al salir de la pantalla se deja de escuchar (-=): Shell reutiliza
        // las páginas y, si no se desuscribe, se acumularían avisos repetidos.
        // Al aparecer se consulta el estado actual por si el teclado ya estaba abierto.
        Appearing += async (s, e) =>
        {
            TecladoEstado.Cambio += AjustarPorTeclado;
            AjustarPorTeclado(TecladoEstado.Visible);
            await RestaurarSesionAlAbrir();

            // Con el login ya visible y la app ociosa, se construye Registro por adelantado (ver PrecargaPantallas).
            await PrecargarRegistro();
        };
        Disappearing += (s, e) => TecladoEstado.Cambio -= AjustarPorTeclado;
    }

    // SESIÓN ABIERTA: solo la primera vez que aparece esta pantalla (al abrir la app). Si quedó un refresh token
    // guardado se renueva la sesión y se entra directo al menú, sin pedir la clave. Mientras se comprueba se oculta
    // el formulario para que no parpadee; si no hay sesión (o venció) el usuario ve el inicio de sesión normal.
    private bool _sesionRevisada;

    private async Task RestaurarSesionAlAbrir()
    {
        if (_sesionRevisada) return;
        _sesionRevisada = true;

        Content.IsVisible = false;
        try
        {
            if (await _auth.RestaurarSesionAsync())
                await _vm.IrAInicioCommand.ExecuteAsync(null);
        }
        finally
        {
            Content.IsVisible = true;
        }
    }

    // PRECARGA: espera un momento para no competir con la animación de entrada del login y construye la
    // pantalla Registro. Así, al tocar "Registrarse", aparece al instante (antes tardaba ~3 s en crearse).
    private static async Task PrecargarRegistro()
    {
        await Task.Delay(400);
        PrecargaPantallas.Calentar();
    }

    // Muestra el logo cuando el teclado está cerrado y lo oculta cuando está abierto.
    private void AjustarPorTeclado(bool tecladoVisible) => ImagenLogo.IsVisible = !tecladoVisible;

    // Al tocar el enlace reacciona (azul oscuro, subrayado y se atenúa) y luego abre la pantalla.
    // Al terminar vuelve a su estado normal, porque Shell reutiliza esta página.
    private async Task AbrirOlvido()
    {
        EnlaceOlvido.TextColor = AzulPresionado;
        EnlaceOlvido.TextDecorations = TextDecorations.Underline;
        await EnlaceOlvido.FadeToAsync(0.5, 90);

        await _navegacion.GoToAsync(RutasApp.DestinoOlvidoClave);

        EnlaceOlvido.TextColor = AzulNormal;
        EnlaceOlvido.TextDecorations = TextDecorations.None;
        EnlaceOlvido.Opacity = 1;
    }

    private async Task Ingresar()
    {
        string correo = CampoCorreo.Text?.Trim() ?? "";
        string clave = CampoClave.Text ?? "";

        // 1) Validación básica: no dejar campos vacíos.
        if (correo == "" || clave == "")
        {
            await DisplayAlertAsync("Faltan datos", "Escribe tu correo y tu contraseña.", "OK");
            return;
        }

        // Se desactiva el botón mientras se verifica, para evitar toques repetidos.
        BotonIngresar.IsEnabled = false;
        try
        {
            // 2) Se le pregunta al backend.
            // BACKEND: aquí debería devolver también un TOKEN de sesión (ver notas en ServicioAutenticacion)
            // y limitar los intentos fallidos de login (bloqueo temporal por correo/IP).
            var resultado = await _auth.IniciarSesionAsync(correo, clave);

            if (!resultado.Exito)
            {
                await DisplayAlertAsync("No se pudo ingresar", resultado.Mensaje, "OK");

                // Cuenta creada pero sin verificar: si el servicio dejó listo el correo a verificar (servicio temporal),
                // se lleva al usuario a escribir el código en vez de dejarlo en el login.
                if (resultado.PendienteVerificar && _auth.CorreoRegistro != "")
                {
                    CampoClave.Text = string.Empty;
                    await _navegacion.GoToAsync(RutasApp.DestinoVerificarCorreo);
                }
                return;
            }

            // 4) Si todo salió bien: se limpia la contraseña y se navega al menú.
            CampoClave.Text = string.Empty;
            await _vm.IrAInicioCommand.ExecuteAsync(null);
        }
        finally
        {
            BotonIngresar.IsEnabled = true;
        }
    }
}
