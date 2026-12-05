using Mobile.Client.Services;
using Xunit;

namespace Mobile.Tests;

// PRUEBAS DEL SERVICIO TEMPORAL (sin emulador ni backend): comprueban los flujos que se prueban a mano en las pantallas.
// Cada prueba crea su propio servicio, así no comparten cuentas. (Cada llamada simula 600 ms de red.)
public class ServicioAutenticacionTemporalTests
{
    private static ServicioAutenticacionTemporal Crear() => new();

    [Fact]
    public async Task La_cuenta_demo_inicia_sesion()
    {
        var auth = Crear();

        var r = await auth.IniciarSesionAsync(ServicioAutenticacionTemporal.CorreoDemo, ServicioAutenticacionTemporal.ClaveDemo);

        Assert.True(r.Exito);
        Assert.NotNull(auth.UsuarioActual);
    }

    [Fact]
    public async Task Una_clave_incorrecta_no_entra()
    {
        var auth = Crear();

        var r = await auth.IniciarSesionAsync(ServicioAutenticacionTemporal.CorreoDemo, "mala-clave");

        Assert.False(r.Exito);
        Assert.Null(auth.UsuarioActual);
    }

    [Fact]
    public async Task Registro_verificacion_y_login_funcionan_de_punta_a_punta()
    {
        var auth = Crear();

        var registro = await auth.RegistrarAsync("Ana Perez", "9876543", "ana@correo.com", "Clave1234", "Clave1234");
        Assert.True(registro.Exito);
        Assert.Equal("ana@correo.com", auth.CorreoRegistro);

        var codigo = auth.CodigoSimuladoRegistro;
        Assert.NotNull(codigo);

        var verificado = await auth.VerificarCorreoAsync(codigo!);
        Assert.True(verificado.Exito);

        var login = await auth.IniciarSesionAsync("ana@correo.com", "Clave1234");
        Assert.True(login.Exito);
    }

    [Fact]
    public async Task Login_sin_verificar_deja_listo_el_codigo_para_verificar()
    {
        var auth = Crear();
        await auth.RegistrarAsync("Luis Gil", "5555555", "luis@correo.com", "Clave1234", "Clave1234");

        // La cuenta quedó sin verificar: al intentar entrar se pide verificar y se emite un código nuevo.
        var login = await auth.IniciarSesionAsync("luis@correo.com", "Clave1234");

        Assert.False(login.Exito);
        Assert.True(login.PendienteVerificar);
        Assert.Equal("luis@correo.com", auth.CorreoRegistro);
        Assert.NotNull(auth.CodigoSimuladoRegistro);
    }

    [Fact]
    public async Task Recuperar_la_clave_de_la_cuenta_demo_funciona_de_punta_a_punta()
    {
        var auth = Crear();

        var solicitud = await auth.SolicitarRecuperacionAsync(ServicioAutenticacionTemporal.CorreoDemo);
        Assert.True(solicitud.Exito);

        var codigo = auth.CodigoSimuladoRecuperacion;
        Assert.NotNull(codigo);

        Assert.True((await auth.ValidarCodigoRecuperacionAsync(codigo!)).Exito);
        Assert.True((await auth.RestablecerClaveAsync("NuevaClave99")).Exito);

        Assert.False((await auth.IniciarSesionAsync(ServicioAutenticacionTemporal.CorreoDemo, ServicioAutenticacionTemporal.ClaveDemo)).Exito);
        Assert.True((await auth.IniciarSesionAsync(ServicioAutenticacionTemporal.CorreoDemo, "NuevaClave99")).Exito);
    }

    [Fact]
    public async Task Recuperar_un_correo_sin_cuenta_responde_igual_pero_no_genera_codigo()
    {
        var auth = Crear();

        var solicitud = await auth.SolicitarRecuperacionAsync("nadie@correo.com");

        Assert.True(solicitud.Exito);
        Assert.Null(auth.CodigoSimuladoRecuperacion);
        Assert.True(auth.EsModoPrueba);
    }

    [Fact]
    public async Task Un_codigo_incorrecto_se_rechaza_y_cuenta_el_intento()
    {
        var auth = Crear();
        await auth.SolicitarRecuperacionAsync(ServicioAutenticacionTemporal.CorreoDemo);
        var bueno = auth.CodigoSimuladoRecuperacion!;
        var malo = bueno == "000000" ? "000001" : "000000";

        var r = await auth.ValidarCodigoRecuperacionAsync(malo);

        Assert.False(r.Exito);
        Assert.Contains("intento", r.Mensaje);
    }
}
