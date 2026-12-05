using Mobile.Client.Navigation;
using Mobile.Client.Services;

namespace Mobile.App.Views;

// PASO 3 de recuperar contraseña: el código ya fue validado; aquí se crea la clave nueva.
// El servicio la envía junto con el correo y el código, y el backend vuelve a comprobar el código.
public partial class NuevaClave : ContentPage
{
    // Servicios que entrega el contenedor de dependencias (se registran en MauiProgram.cs).
    private readonly INavegacionService _navegacion;
    private readonly IServicioAutenticacion _auth;

    public NuevaClave(INavegacionService navegacion, IServicioAutenticacion auth)
    {
        InitializeComponent();
        _navegacion = navegacion;
        _auth = auth;

        BotonGuardar.Clicked += async (s, e) => await Guardar();

        // Enlace de abajo: vuelve a escribir el código (sigue siendo válido: solo se gasta al guardar la clave).
        BotonAtras.Clicked += async (s, e) => await Atras();
        // "Iniciar sesión" (barra de arriba): al login.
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

    private async Task Atras()
    {
        CampoClave.Unfocus();
        CampoConfirmar.Unfocus();
        await _navegacion.GoToAsync(RutasApp.DestinoCodigoRecuperacion);
    }

    private async Task IrAlLogin()
    {
        CampoClave.Unfocus();
        CampoConfirmar.Unfocus();
        await _navegacion.GoToAsync(RutasApp.DestinoIniciarSesion);
    }

    // Shell reutiliza la página: se limpian los campos cada vez que se entra.
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        CampoClave.Text = CampoConfirmar.Text = string.Empty;
    }

    private async Task Guardar()
    {
        string clave = CampoClave.Text ?? "";
        string confirmar = CampoConfirmar.Text ?? "";

        // Mismas reglas que el registro: entre 8 y 64 caracteres (igual que el backend: Usuario.LongitudClaveMin / Max).
        // BACKEND: esta política es provisional. El backend debe imponer la suya (idealmente más exigente)
        // y esta pantalla se ajustará a ella. Además debe volver a validar el código/token aquí.
        if (clave.Length is < 8 or > 64)
        {
            await DisplayAlertAsync("Revisa tus datos", "La contraseña debe tener entre 8 y 64 caracteres.", "OK");
            return;
        }

        if (clave != confirmar)
        {
            await DisplayAlertAsync("Revisa tus datos", "Las contraseñas no coinciden.", "OK");
            return;
        }

        BotonGuardar.IsEnabled = false;
        try
        {
            // BACKEND: este envío lleva correo + código ya validado + clave nueva. Más sólido: que lleve un
            // token de un solo uso (ver nota 2 en ServicioAutenticacion). Al cambiar la clave, el backend
            // debería invalidar las sesiones abiertas y el código/token usado.
            var resultado = await _auth.RestablecerClaveAsync(clave);

            if (!resultado.Exito)
            {
                await DisplayAlertAsync("No se pudo guardar", resultado.Mensaje, "OK");
                return;
            }

            await DisplayAlertAsync("¡Listo!", "Tu contraseña fue actualizada. Inicia sesión con la nueva.", "OK");
            await _navegacion.GoToAsync(RutasApp.DestinoIniciarSesion);
        }
        finally
        {
            BotonGuardar.IsEnabled = true;
        }
    }
}
