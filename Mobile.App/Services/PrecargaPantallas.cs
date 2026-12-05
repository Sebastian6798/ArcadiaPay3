using Microsoft.Extensions.DependencyInjection;
using Mobile.App.Views;

namespace Mobile.App.Services
{
    // ─────────────────────────────────────────────────────────────────────────────
    // PrecargaPantallas
    //
    // PROBLEMA: Shell crea cada pantalla la PRIMERA vez que se navega a ella. "Registro" es pesada
    // (5 campos de UraniumUI con sombras), así que al tocar "Registrarse" la app se quedaba ~3 segundos
    // construyéndola antes de mostrarla.
    //
    // SOLUCIÓN: construir "Registro" por adelantado, cuando el usuario está mirando el login y la app
    // está ociosa. Cuando toque "Registrarse" la pantalla ya existe y solo se muestra.
    //   • IniciarSesion llama a Calentar() un momento después de aparecer.
    //   • AppShell le dice a Shell que, para la ruta Registro, use ESTA misma instancia (propiedad Registro)
    //     en lugar de crear otra. Así el trabajo no se hace dos veces.
    //
    // La instancia se la pide al contenedor de dependencias y se guarda: Shell ya reutiliza las páginas, por lo que el
    // comportamiento no cambia. RELACIÓN CON EL BACKEND: ninguna. Es solo interfaz.
    // ─────────────────────────────────────────────────────────────────────────────
    public static class PrecargaPantallas
    {
        private static Registro? _registro;
        private static IServiceProvider? _servicios;

        // AppShell la llama al crearse: se guarda el contenedor de dependencias para pedirle la pantalla Registro,
        // que necesita servicios en su constructor (así recibe los mismos que el resto de la app).
        public static void Configurar(IServiceProvider servicios) => _servicios = servicios;

        // Devuelve la pantalla Registro; la crea la primera vez que se pide (por la precarga o por Shell).
        public static Registro Registro => _registro ??= (_servicios
            ?? throw new InvalidOperationException("PrecargaPantallas.Configurar no se ha llamado."))
            .GetRequiredService<Registro>();

        // Fuerza la creación ahora (si ya existe, no hace nada).
        public static void Calentar() => _ = Registro;
    }
}
