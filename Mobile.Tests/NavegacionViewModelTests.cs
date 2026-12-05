using Mobile.Client.Navigation;
using Mobile.Client.Services;
using Mobile.Client.ViewModels;
using Xunit;

namespace Mobile.Tests;

// PRUEBAS DEL VIEWMODEL (sin emulador): NavegacionViewModel vive en Mobile.Client y solo conoce las interfaces
// INavegacionService e IDialogoService, así que aquí se le entregan versiones falsas (ver Falsos.cs).
public class NavegacionViewModelTests
{
    private static (NavegacionViewModel vm, NavegacionFalsa nav, DialogoFalso dialogo) Crear()
    {
        var nav = new NavegacionFalsa();
        var dialogo = new DialogoFalso();
        return (new NavegacionViewModel(nav, dialogo, new ServicioAutenticacionTemporal()), nav, dialogo);
    }

    [Fact]
    public async Task Seleccionar_una_pestana_navega_a_su_ruta()
    {
        var (vm, nav, _) = Crear();

        await vm.SeleccionarTabCommand.ExecuteAsync("Carrito");

        Assert.Equal(TabPrincipal.Carrito, vm.TabActual);
        Assert.Equal(new[] { "//Carrito" }, nav.Rutas);
    }

    [Fact]
    public async Task Seleccionar_la_pestana_actual_no_navega()
    {
        var (vm, nav, _) = Crear();

        await vm.SeleccionarTabCommand.ExecuteAsync(TabPrincipal.Inicio);

        Assert.Empty(nav.Rutas);
    }

    [Fact]
    public async Task Ir_a_inicio_siempre_navega()
    {
        var (vm, nav, _) = Crear();

        await vm.IrAInicioCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "//Inicio" }, nav.Rutas);
    }

    [Fact]
    public async Task Cerrar_sesion_cancelado_no_navega()
    {
        var (vm, nav, dialogo) = Crear();
        dialogo.Respuesta = false;

        await vm.CerrarSesionCommand.ExecuteAsync(null);

        Assert.Empty(nav.Rutas);
    }

    [Fact]
    public async Task Cerrar_sesion_confirmado_vuelve_al_login()
    {
        var (vm, nav, dialogo) = Crear();
        dialogo.Respuesta = true;

        await vm.CerrarSesionCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "//IniciarSesion" }, nav.Rutas);
    }
}
