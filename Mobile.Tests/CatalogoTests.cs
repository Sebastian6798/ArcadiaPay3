using Mobile.Client.Models;
using Mobile.Client.Navigation;
using Mobile.Client.Services;
using Mobile.Client.ViewModels;
using Xunit;

namespace Mobile.Tests;

// PRUEBAS DEL CATÁLOGO DE HILOS (sin emulador): datos, carrito, rutas y los 3 ViewModels (Catalogo, Hilos y DetalleHilo).
public class CatalogoTests
{
    private static (DetalleHiloViewModel vm, NavegacionFalsa nav, DialogoFalso dialogo, CarritoService carrito) CrearDetalle(string tipo = "Coser")
    {
        var nav = new NavegacionFalsa();
        var dialogo = new DialogoFalso();
        var carrito = new CarritoService();
        var vm = new DetalleHiloViewModel(nav, new CatalogoTemporalService(), carrito, dialogo);
        vm.Cargar(tipo);
        return (vm, nav, dialogo, carrito);
    }

    // ── Datos ──
    [Fact]
    public void El_catalogo_tiene_las_3_secciones_con_precio_cercano_a_1_dolar_y_varios_colores()
    {
        var hilos = new CatalogoTemporalService().ObtenerHilos();

        Assert.Equal(new[] { TipoHilo.Coser, TipoHilo.Tejer, TipoHilo.Cono }, hilos.Select(h => h.Tipo));
        Assert.All(hilos, h =>
        {
            Assert.InRange(h.PrecioUnitario, 0.8m, 1.3m);
            Assert.True(h.Colores.Count >= 3);
            Assert.All(h.Colores, c => Assert.True(c.Stock > 0));
        });
    }

    // ── Rutas ──
    [Theory]
    [InlineData("Coser", TipoHilo.Coser)]
    [InlineData("tejer", TipoHilo.Tejer)]
    [InlineData("CONO", TipoHilo.Cono)]
    public void El_texto_se_convierte_en_su_tipo_de_hilo(string texto, TipoHilo esperado)
    {
        Assert.True(RutasApp.TryObtenerTipoHilo(texto, out var tipo));
        Assert.Equal(esperado, tipo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Lana")]
    [InlineData("7")]
    [InlineData(null)]
    public void Un_tipo_desconocido_se_ignora(string? texto)
    {
        Assert.False(RutasApp.TryObtenerTipoHilo(texto, out _));
    }

    [Fact]
    public void La_ruta_del_detalle_lleva_el_tipo_y_es_relativa()
    {
        Assert.Equal("DetalleHilo?tipo=Tejer", RutasApp.DestinoDetalleHilo(TipoHilo.Tejer));
        Assert.DoesNotContain("//", RutasApp.DestinoCatalogoHilos);
    }

    // ── Carrito ──
    [Fact]
    public void El_carrito_suma_las_unidades_del_mismo_producto_y_color()
    {
        var carrito = new CarritoService();
        carrito.Agregar(new ItemCarrito(TipoHilo.Coser, "Hilo de coser", "Rojo", "#DC2626", 0.90m, 2));
        carrito.Agregar(new ItemCarrito(TipoHilo.Coser, "Hilo de coser", "Rojo", "#DC2626", 0.90m, 3));
        carrito.Agregar(new ItemCarrito(TipoHilo.Coser, "Hilo de coser", "Azul", "#2563EB", 0.90m, 1));

        Assert.Equal(2, carrito.Items.Count);
        Assert.Equal(5, carrito.CantidadDe(TipoHilo.Coser, "Rojo"));
        Assert.Equal(6, carrito.CantidadTotal);
        Assert.Equal(5.40m, carrito.Total);
    }

    // ── Pantallas Catálogo e Hilos ──
    [Fact]
    public async Task El_boton_Hilos_abre_las_3_secciones()
    {
        var nav = new NavegacionFalsa();

        await new CatalogoViewModel(nav).IrAHilosCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "CatalogoHilos" }, nav.Rutas);
    }

    [Fact]
    public async Task Tocar_una_seccion_abre_su_detalle_y_Volver_regresa()
    {
        var nav = new NavegacionFalsa();
        var vm = new HilosViewModel(nav);

        await vm.AbrirSeccionCommand.ExecuteAsync("Cono");
        await vm.AbrirSeccionCommand.ExecuteAsync("algo-raro");   // no hace nada
        await vm.VolverCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "DetalleHilo?tipo=Cono" }, nav.Rutas);
        Assert.Equal(1, nav.VecesAtras);
    }

    // ── Detalle ──
    [Fact]
    public void El_detalle_arranca_con_el_primer_color_y_una_unidad()
    {
        var (vm, _, _, _) = CrearDetalle();

        Assert.Equal("Hilo de coser", vm.Nombre);
        Assert.Equal("Blanco", vm.ColorSeleccionado!.Nombre);
        Assert.True(vm.ColorSeleccionado.EstaSeleccionado);
        Assert.Equal(40, vm.Disponibles);
        Assert.Equal(1, vm.Cantidad);
        Assert.Equal("$0.90 por unidad", vm.PrecioTexto);
    }

    [Fact]
    public void Elegir_otro_color_cambia_las_unidades_disponibles()
    {
        var (vm, _, _, _) = CrearDetalle();

        vm.Colores.First(c => c.Nombre == "Amarillo").SeleccionarCommand.Execute(null);

        Assert.Equal("Amarillo", vm.ColorSeleccionado!.Nombre);
        Assert.Equal(9, vm.Disponibles);
        Assert.Equal(1, vm.Colores.Count(c => c.EstaSeleccionado));
    }

    [Fact]
    public void La_cantidad_no_pasa_del_stock_ni_baja_de_uno()
    {
        var (vm, _, _, _) = CrearDetalle();
        vm.Colores.First(c => c.Nombre == "Amarillo").SeleccionarCommand.Execute(null);   // 9 disponibles

        for (int i = 0; i < 20; i++) vm.AumentarCommand.Execute(null);
        Assert.Equal(9, vm.Cantidad);
        Assert.False(vm.PuedeAumentar);

        for (int i = 0; i < 20; i++) vm.DisminuirCommand.Execute(null);
        Assert.Equal(1, vm.Cantidad);
        Assert.False(vm.PuedeDisminuir);
    }

    [Fact]
    public async Task Anadir_al_carrito_guarda_las_unidades_y_baja_las_disponibles()
    {
        var (vm, nav, dialogo, carrito) = CrearDetalle();
        vm.Colores.First(c => c.Nombre == "Amarillo").SeleccionarCommand.Execute(null);
        vm.AumentarCommand.Execute(null);   // 2 unidades
        dialogo.Respuesta = false;          // "Seguir comprando"

        await vm.AgregarAlCarritoCommand.ExecuteAsync(null);

        Assert.Equal(2, carrito.CantidadDe(TipoHilo.Coser, "Amarillo"));
        Assert.Equal(7, vm.Disponibles);
        Assert.Equal(1, vm.Cantidad);
        Assert.Equal("Añadido al carrito", dialogo.UltimoTitulo);
        Assert.Empty(nav.Rutas);   // no navegó: el usuario eligió seguir comprando
    }

    [Fact]
    public async Task Despues_de_anadir_se_puede_ir_al_carrito()
    {
        var (vm, nav, dialogo, _) = CrearDetalle();
        dialogo.Respuesta = true;   // "Ver carrito"

        await vm.AgregarAlCarritoCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "//Carrito" }, nav.Rutas);
    }

    [Fact]
    public async Task No_se_puede_agregar_mas_de_lo_que_hay_en_total()
    {
        var (vm, _, dialogo, carrito) = CrearDetalle();
        vm.Colores.First(c => c.Nombre == "Amarillo").SeleccionarCommand.Execute(null);   // 9 en stock
        dialogo.Respuesta = false;

        for (int i = 0; i < 20; i++) vm.AumentarCommand.Execute(null);
        await vm.AgregarAlCarritoCommand.ExecuteAsync(null);   // agrega las 9

        Assert.Equal(0, vm.Disponibles);
        Assert.Equal("Agotado", vm.TextoStock);
        Assert.False(vm.PuedeAgregar);

        await vm.AgregarAlCarritoCommand.ExecuteAsync(null);   // ya no hace nada
        Assert.Equal(9, carrito.CantidadDe(TipoHilo.Coser, "Amarillo"));
    }

    [Fact]
    public async Task Volver_desde_el_detalle_regresa_una_pantalla()
    {
        var (vm, nav, _, _) = CrearDetalle("Tejer");

        await vm.VolverCommand.ExecuteAsync(null);

        Assert.Equal(1, nav.VecesAtras);
        Assert.Equal("Hilo de tejer", vm.Nombre);
    }
}
