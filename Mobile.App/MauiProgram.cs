﻿using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Mobile.App.Services;
using Mobile.App.Views;
using Mobile.Client.Navigation;
using Mobile.Client.Services;
using Mobile.Client.ViewModels;
using UraniumUI;

namespace Mobile.App
{
    public static class MauiProgram
    {
        // true  → ServicioAutenticacionTemporal: todo en memoria, SIN backend ni correo real (solo para probar las vistas).
        //         Cuenta demo: cliente@arcadia.test · Arcadia123. Los códigos se muestran en pantalla ("Modo prueba").
        // false → ServicioAutenticacion: habla con la API real (hay que encender el backend y ajustar su UrlBase).
        // Las pantallas no cambian: todas usan IServicioAutenticacion.
        private const bool UsarServicioTemporal = true;

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiCommunityToolkit()
                .UseUraniumUI()
                .UseUraniumUIMaterial()
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddMaterialSymbolsFonts();
                });

            // ── INYECCIÓN DE DEPENDENCIAS ─────────────────────────────────────────────
            // Aquí se registra qué clase entrega el contenedor cuando alguien pide una interfaz, un ViewModel o una
            // pantalla en su constructor. El orden de las capas es:
            //   Views (Mobile.App) → ViewModels (Mobile.Client) → interfaces (Mobile.Client) ← servicios reales (Mobile.App)
            // Singleton = una sola instancia para toda la app; Transient = una nueva cada vez que se pide.
            builder.Services.AddSingleton<INavegacionService, NavegacionService>();
            builder.Services.AddSingleton<IDialogoService, DialogoService>();

            // Autenticación: UNA sola instancia (el servicio temporal guarda las cuentas en memoria). La sesión (refresh
            // token) se guarda en el almacén cifrado del teléfono; se le entrega al servicio al crearlo.
            builder.Services.AddSingleton<IAlmacenSesion, AlmacenSesionSeguro>();
            builder.Services.AddSingleton<IServicioAutenticacion>(sp =>
            {
                IServicioAutenticacion servicio = UsarServicioTemporal
                    ? new ServicioAutenticacionTemporal()
                    : new ServicioAutenticacion();
                servicio.Almacen = sp.GetRequiredService<IAlmacenSesion>();
                return servicio;
            });
            builder.Services.AddSingleton<NavegacionViewModel>();

            // Catálogo: datos de prueba y carrito en memoria (una sola instancia, para que el carrito se conserve).
            builder.Services.AddSingleton<ICatalogoService, CatalogoTemporalService>();
            builder.Services.AddSingleton<ICarritoService, CarritoService>();
            builder.Services.AddTransient<CatalogoViewModel>();
            builder.Services.AddTransient<HilosViewModel>();
            builder.Services.AddTransient<DetalleHiloViewModel>();

            // El Shell y las pantallas de la app. Shell las crea con el contenedor al navegar (ContentTemplate de AppShell.xaml).
            builder.Services.AddSingleton<AppShell>();
            builder.Services.AddTransient<IniciarSesion>();
            builder.Services.AddTransient<Registro>();
            builder.Services.AddTransient<VerificarCorreo>();
            builder.Services.AddTransient<OlvidoClave>();
            builder.Services.AddTransient<CodigoRecuperacion>();
            builder.Services.AddTransient<NuevaClave>();
            builder.Services.AddTransient<Inicio>();
            builder.Services.AddTransient<Catalogo>();
            builder.Services.AddTransient<CatalogoHilos>();
            builder.Services.AddTransient<DetalleHilo>();
            builder.Services.AddTransient<Carrito>();
            builder.Services.AddTransient<Historial>();
            builder.Services.AddTransient<Cuenta>();

#if DEBUG

    		builder.Logging.AddDebug();
#endif

#if ANDROID
            // ── CAMPOS SIN SUGERENCIAS (solo Android) ─────────────────────────────────
            // FUNCIÓN: marca TODOS los campos de texto (Entry, incluidos los de UraniumUI) con la
            // bandera "TextFlagNoSuggestions". Así Android no activa la autocorrección ni la barra de
            // sugerencias de palabras sobre el teclado. Se hace aquí, una sola vez, en lugar de
            // repetirlo en cada campo de cada pantalla.
            // DETALLES:
            //   • Se SUMA la bandera al tipo de entrada existente (| = "y además"), sin quitar lo que
            //     MAUI ya puso (correo, contraseña oculta, etc.).
            //   • Los iconos de la barra de Gboard (portapapeles, micrófono...) pertenecen al teclado
            //     del usuario; la app no puede quitarlos.
            //   • Beneficio de seguridad: la contraseña y el código no quedan en el diccionario
            //     de sugerencias del teclado.
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("SinSugerencias", (handler, view) =>
            {
                var tipo = handler.PlatformView.InputType;
                if ((tipo & Android.Text.InputTypes.TextFlagNoSuggestions) == 0)
                {
                    handler.PlatformView.InputType = tipo | Android.Text.InputTypes.TextFlagNoSuggestions;
                }
            });
#endif

            return builder.Build();
        }
    }
}
