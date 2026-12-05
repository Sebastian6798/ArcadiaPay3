using Mobile.Client.Navigation;
using Xunit;

namespace Mobile.Tests;

// PRUEBAS DE LAS RUTAS (sin emulador): RutasApp y TabPrincipal viven en Mobile.Client y no dependen de MAUI.
public class RutasTests
{
    [Theory]
    [InlineData(TabPrincipal.Inicio, "//Inicio")]
    [InlineData(TabPrincipal.Catalogo, "//Catalogo")]
    [InlineData(TabPrincipal.Carrito, "//Carrito")]
    [InlineData(TabPrincipal.Historial, "//Historial")]
    [InlineData(TabPrincipal.Cuenta, "//Cuenta")]
    public void Cada_pestana_se_convierte_en_su_ruta(TabPrincipal tab, string esperada)
    {
        Assert.Equal(esperada, RutasApp.DeTab(tab));
    }

    [Theory]
    [InlineData("//Historial", TabPrincipal.Historial)]
    [InlineData("//IMPL_Carrito/Carrito", TabPrincipal.Carrito)]
    [InlineData("//Cuenta?x=1", TabPrincipal.Cuenta)]
    public void Una_ruta_de_pestana_se_convierte_en_su_pestana(string ruta, TabPrincipal esperada)
    {
        Assert.True(RutasApp.TryObtenerTab(ruta, out var tab));
        Assert.Equal(esperada, tab);
    }

    [Theory]
    [InlineData("//IniciarSesion")]
    [InlineData("")]
    [InlineData(null)]
    public void Lo_que_no_es_una_pestana_se_ignora(string? ruta)
    {
        Assert.False(RutasApp.TryObtenerTab(ruta, out _));
    }
}
