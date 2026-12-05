using Mobile.Client.Navigation;
using System.Net.Mail;
using Mobile.Client.Services;

namespace Mobile.App.Views;

public partial class Registro : ContentPage
{
    // Servicios que entrega el contenedor de dependencias (se registran en MauiProgram.cs).
    private readonly INavegacionService _navegacion;
    private readonly IServicioAutenticacion _auth;

    public Registro(INavegacionService navegacion, IServicioAutenticacion auth)
    {
        InitializeComponent();
        _navegacion = navegacion;
        _auth = auth;

        // Los botones se conectan por código (no en el XAML).
        BotonCrearCuenta.Clicked += async (s, e) => await CrearCuenta();

        // "Iniciar sesión" (arriba) regresa a la pantalla de login.
        BotonIrLogin.Clicked += async (s, e) => await Atras();
    }

    // BOTÓN ATRÁS DEL TELÉFONO (Android): vuelve al login en lugar de cerrar la app.
    // Devolver true le dice a Shell "ya lo manejé yo".
    protected override bool OnBackButtonPressed()
    {
        _ = Atras();
        return true;
    }

    private async Task Atras() => await _navegacion.GoToAsync(RutasApp.DestinoIniciarSesion);

    private async Task CrearCuenta()
    {
        string nombre = CampoNombre.Text?.Trim() ?? "";
        string cedula = CampoCedula.Text?.Trim() ?? "";
        string correo = CampoCorreo.Text?.Trim() ?? "";
        string clave = CampoClave.Text ?? "";
        string confirmar = CampoConfirmar.Text ?? "";

        // 1) Validaciones: si algo falla, se avisa y se detiene el registro.
        string? error = Validar(nombre, cedula, correo, clave, confirmar);
        if (error is not null)
        {
            await DisplayAlertAsync("Revisa tus datos", error, "OK");
            return;
        }

        BotonCrearCuenta.IsEnabled = false;
        try
        {
            // 2) El backend valida de nuevo, encripta la contraseña y crea la cuenta.
            var resultado = await _auth.RegistrarAsync(nombre, cedula, correo, clave, confirmar);

            if (!resultado.Exito)
            {
                await DisplayAlertAsync("No se pudo crear la cuenta", resultado.Mensaje, "OK");
                return;
            }

            // 3) Datos aceptados (la cuenta aún NO existe): se limpia el formulario y se manda a la
            //    pantalla VerificarCorreo para escribir el código. El backend ya lo envió al correo.
            //    RutasApp.DestinoVerificarCorreo es la ruta definida en AppShell.xaml.
            LimpiarCampos();
            await _navegacion.GoToAsync(RutasApp.DestinoVerificarCorreo);
        }
        finally
        {
            BotonCrearCuenta.IsEnabled = true;
        }
    }

    // Devuelve el mensaje del primer problema encontrado, o null si todo está bien.
    // BACKEND: estas reglas son solo una ayuda rápida para el usuario. El backend debe repetir TODAS las
    // validaciones (cédula, correo, política de clave) y además impedir correos o cédulas duplicadas.
    private static string? Validar(string nombre, string cedula, string correo,
                                   string clave, string confirmar)
    {
        if (nombre == "" || cedula == "" || correo == "" || clave == "" || confirmar == "")
            return "Completa todos los campos.";

        if (!cedula.All(char.IsDigit) || cedula.Length < 6 || cedula.Length > 9)
            return "La cédula debe tener solo números (entre 6 y 9 dígitos).";

        if (!MailAddress.TryCreate(correo, out _) || !correo.Contains('.'))
            return "El correo no es válido.";

        // Debe coincidir con la regla del backend (Usuario.LongitudClaveMin / LongitudClaveMax) y con el MaxLength de los campos.
        if (clave.Length < 8 || clave.Length > 64)
            return "La contraseña debe tener entre 8 y 64 caracteres.";

        if (clave != confirmar)
            return "Las contraseñas no coinciden.";

        return null;
    }

    private void LimpiarCampos()
    {
        CampoNombre.Text = CampoCedula.Text = CampoCorreo.Text =
            CampoClave.Text = CampoConfirmar.Text = string.Empty;
    }
}
