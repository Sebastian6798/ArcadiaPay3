using UraniumUI.Icons.MaterialSymbols;
using UraniumUI.Material.Controls;

namespace Mobile.App.Services
{
    // ─────────────────────────────────────────────────────────────────────────────
    // AlternarContrasenaBehavior  (ARCHIVO NUEVO)
    //
    // FUNCIÓN: es el botón del "ojo" de los campos de contraseña. Al tocarlo muestra u oculta lo escrito.
    //
    // POR QUÉ NO SE USA EL ADJUNTO DE UraniumUI (TextFieldPasswordShowHideAttachment): sus iconos salían casi
    // transparentes y la librería no permite cambiarles el color. Este comportamiento usa MAUI normal y los iconos
    // llevan el turquesa de la paleta de la app.
    //
    // CÓMO SE USA (en el XAML, junto al campo): un ImageButton con este comportamiento y el campo en "Campo":
    //     <ImageButton>
    //         <ImageButton.Behaviors>
    //             <services:AlternarContrasenaBehavior Campo="{x:Reference CampoClave}" />
    //         </ImageButton.Behaviors>
    //     </ImageButton>
    // El campo debe tener IsPassword="True" para que empiece OCULTO; el ojo lo muestra o lo vuelve a ocultar.
    //   • Contraseña oculta  → icono de ojo abierto (tócalo para ver).
    //   • Contraseña visible → icono de ojo tachado (tócalo para ocultar).
    //
    // RELACIÓN CON EL BACKEND: ninguna. Es solo interfaz.
    // ─────────────────────────────────────────────────────────────────────────────
    public class AlternarContrasenaBehavior : Behavior<ImageButton>
    {
        private static readonly Color ColorIcono = Color.FromArgb("#168B94");

        // Campo de contraseña que controla este botón.
        public static readonly BindableProperty CampoProperty = BindableProperty.Create(
            nameof(Campo), typeof(TextField), typeof(AlternarContrasenaBehavior),
            propertyChanged: (b, _, _) => ((AlternarContrasenaBehavior)b).ActualizarIcono());

        public TextField? Campo
        {
            get => (TextField?)GetValue(CampoProperty);
            set => SetValue(CampoProperty, value);
        }

        private ImageButton? _boton;

        protected override void OnAttachedTo(ImageButton boton)
        {
            base.OnAttachedTo(boton);
            _boton = boton;
            boton.Clicked += AlTocar;
            ActualizarIcono();
        }

        protected override void OnDetachingFrom(ImageButton boton)
        {
            boton.Clicked -= AlTocar;
            _boton = null;
            base.OnDetachingFrom(boton);
        }

        // Invierte entre oculto y visible y cambia el icono.
        private void AlTocar(object? sender, EventArgs e)
        {
            if (Campo is null) return;

            Campo.IsPassword = !Campo.IsPassword;
            ActualizarIcono();
        }

        private void ActualizarIcono()
        {
            if (_boton is null) return;

            bool oculta = Campo?.IsPassword ?? true;
            _boton.Source = Icono(oculta ? MaterialOutlined.Visibility : MaterialOutlined.Visibility_off);
        }

        private static FontImageSource Icono(string glifo) => new()
        {
            FontFamily = "MaterialOutlined",
            Glyph = glifo,
            Color = ColorIcono,
            Size = 24
        };
    }
}
