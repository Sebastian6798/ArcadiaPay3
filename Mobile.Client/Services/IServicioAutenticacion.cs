using Mobile.Client.Models;

namespace Mobile.Client.Services;

// Contrato que usan TODAS las pantallas para iniciar sesión, registrarse y recuperar la clave.
// Hay dos implementaciones intercambiables (se elige en MauiProgram.cs, sin tocar ninguna pantalla):
//   • ServicioAutenticacionTemporal → todo en memoria, SIN backend ni correo real (para probar las vistas).
//   • ServicioAutenticacion         → habla con la API real (necesita el backend encendido).
public interface IServicioAutenticacion
{
    // ── Estado ──
    Usuario? UsuarioActual { get; }                 // null = nadie ha iniciado sesión
    IAlmacenSesion? Almacen { get; set; }           // dónde guardar el refresh token (solo lo usa el servicio real)
    event Action? SesionExpirada;                   // la sesión terminó: la app debe volver al login
    string CorreoRegistro { get; }                  // correo que se está verificando (pantalla VerificarCorreo)
    string CorreoRecuperacion { get; }              // correo al que se envió el código de recuperación

    // ── Solo para el servicio temporal ──
    // true = servicio temporal (sin backend ni correo). Las pantallas lo usan para mostrar avisos de "Modo prueba".
    bool EsModoPrueba { get; }

    // Como no se envía ningún correo, el servicio temporal "entrega" el código por aquí para que la pantalla
    // lo muestre. El servicio real siempre devuelve null (el código llega al correo de verdad).
    string? CodigoSimuladoRegistro { get; }
    string? CodigoSimuladoRecuperacion { get; }

    // ── Sesión ──
    Task<Resultado> IniciarSesionAsync(string correo, string clave);
    Task<bool> RestaurarSesionAsync();
    void CerrarSesion();

    // ── Registro + verificación del correo (Registro → VerificarCorreo) ──
    Task<Resultado> RegistrarAsync(string nombre, string cedula, string correo, string clave, string confirmarClave);
    Task<Resultado> VerificarCorreoAsync(string codigo);
    Task<Resultado> ReenviarCodigoRegistroAsync();
    Task CancelarRegistroAsync();

    // ── Recuperar contraseña (OlvidoClave → CodigoRecuperacion → NuevaClave) ──
    Task<Resultado> SolicitarRecuperacionAsync(string correo);
    Task<Resultado> ValidarCodigoRecuperacionAsync(string codigo);
    Task<Resultado> ReenviarCodigoRecuperacionAsync();
    Task<Resultado> RestablecerClaveAsync(string clave);
}
