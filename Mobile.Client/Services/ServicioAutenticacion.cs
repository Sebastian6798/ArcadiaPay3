using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mobile.Client.Models;

namespace Mobile.Client.Services;

// ─────────────────────────────────────────────────────────────────────────────
// AUTENTICACIÓN CON EL BACKEND (servicio REAL). Hoy NO se usa: Servicios.cs apunta al servicio temporal en memoria
// (ServicioAutenticacionTemporal) porque este proyecto quedó solo con la parte móvil. Se reactiva con UsarServicioTemporal = false.
//
// La app NUNCA envía correos ni guarda usuarios: solo le habla a la API.
// El backend es quien genera el código de 6 dígitos y lo manda al correo.
//
// Endpoints de la API (todos POST, bajo UrlBase):
//   usuarios                 { nombreCompleto, cedula, correo, clave, confirmarClave } → 202: crea la cuenta (rol Cliente) con el correo SIN verificar;
//                            envía el código al correo (no podrá iniciar sesión hasta verificarlo)
//   usuarios/iniciar-sesion  { correo, clave }  → devuelve { id, nombreCompleto, cedula, correo, rol, accessToken, accessTokenExpiraEn,
//                            refreshToken, refreshTokenExpiraEn }  (rol: "Cliente" o "Administrador")
//                            5 claves incorrectas seguidas bloquean la cuenta 15 minutos (423)
//
// Sesión (todos POST, bajo UrlBase):
//   renovar-sesion           { refreshToken }   → mismo JSON del inicio de sesión (el refresh token usado queda revocado)
//   cerrar-sesion            { refreshToken }   · revoca el refresh token de este dispositivo
//
// Los errores llegan como { status, title, detail }; "detail" es el texto para el usuario:
//   400 datos inválidos · 409 cédula o correo duplicado · 401 credenciales inválidas · 403 usuario inactivo
//
// Verificación de correo y recuperación de clave (todos POST, bajo UrlBase; responden 200 sin cuerpo):
//   verificar-correo  { correo, codigo }         · código correcto → AHORA queda verificado el correo
//   reenviar-codigo   { correo }                 · código nuevo para la cuenta sin verificar
//   cancelar-registro { correo }                 · el usuario retrocedió: se borra la cuenta sin verificar
//   olvide-clave      { correo }                 · envía el código para recuperar la clave
//   validar-codigo    { correo, codigo }         · comprueba el código sin gastarlo
//   restablecer-clave { correo, codigo, clave }  · cambia la clave y gasta el código
//
// Hasta que se escribe el código correcto la cuenta existe pero NO puede iniciar sesión (403 con pendienteVerificar);
// la cuenta sin verificar se borra al retroceder o caduca sola a los 30 minutos sin actividad.
//
// ═════════════════════ NOTAS PARA EL BACKEND (lo que debe mejorarse/cambiarse) ═════════════════════
//
// 1) CÓDIGOS DE 6 DÍGITOS (registro y recuperación)
//    • Generarlos con un generador criptográficamente seguro (RandomNumberGenerator), no con Random.
//    • Guardar solo el HASH del código, nunca el código en claro, junto con su fecha de expiración.
//    • Expiración corta (p. ej. 10 minutos) y de UN SOLO USO: se invalida al usarse o al pedir uno nuevo.
//    • Límite de intentos (p. ej. 5 fallos y el código se invalida). Sin esto, 1.000.000 de
//      combinaciones se pueden probar por fuerza bruta.
//    • Límite de reenvíos: espera mínima entre envíos y tope por hora (por correo y por IP).
//    • Si cambia la longitud del código, hay que ajustar LongitudCodigo en VerificarCorreo.xaml.cs y
//      CodigoRecuperacion.xaml.cs, y las casillas de VerificarCorreo.xaml y CodigoRecuperacion.xaml.
//
// 2) TOKEN DE RESTABLECIMIENTO (cambio más importante en recuperar clave)
//    • Hoy la app guarda el código ya validado (_codigoValidado) y lo reenvía en "restablecer-clave".
//    • Más sólido: "validar-codigo" devuelve un TOKEN de un solo uso y vida corta, y
//      "restablecer-clave" recibe { correo, token, clave } en lugar del código.
//    • Si se adopta, en la app solo cambian _codigoValidado y el cuerpo de RestablecerClaveAsync.
//
// 3) SESIÓN Y AUTENTICACIÓN  (IMPLEMENTADO en el backend y en este servicio)
//    • El login devuelve un access token (JWT, 15 min) y un refresh token (7 días, de un solo uso).
//    • Este servicio manda "Authorization: Bearer <accessToken>" y, si el servidor responde 401, renueva la sesión
//      una sola vez con el refresh token y reintenta. Si el refresh token también venció se dispara SesionExpirada.
//    • La sesión se conserva al cerrar la app: el refresh token se guarda en SecureStorage (IAlmacenSesion, implementado
//      en Mobile.App) y RestaurarSesionAsync lo cambia por un par nuevo al abrirla.
//    • Cerrar sesión revoca el refresh token en el servidor (cerrar-sesion).
//
// 4) CONTRASEÑAS
//    • Guardarlas con un hash para contraseñas (Argon2id o bcrypt), nunca en claro.
//    • La app limita la clave a 8–64 caracteres, igual que el backend (Usuario.LongitudClaveMin/Max). El backend debe validar su propia
//      política (p. ej. mínimo 8, sin tope tan corto) y la app deberá ajustarse a ella.
//
// 5) PRIVACIDAD DE RESPUESTAS
//    • "olvide-clave" y "reenviar-codigo" deben responder IGUAL exista o no el correo
//      (para no revelar qué correos están registrados).
//
// 6) VALIDACIÓN DOBLE
//    • Las validaciones de la app (cédula, correo, longitud de clave) son solo comodidad para el usuario.
//      El backend debe volver a validar TODO: nunca confiar en lo que llega del móvil.
//
// 7) TRANSPORTE Y DESPLIEGUE
//    • Producción siempre con https (certificado válido). Ajustar UrlBase abajo.
//    • Respuestas coherentes: 200 éxito; 4xx con { mensaje } para errores del usuario; 403 con
//      { mensaje, pendienteVerificar: true } si el correo no está verificado; 429 si hay demasiados intentos.
// ════════════════════════════════════════════════════════════════════════════════════════════════
// ─────────────────────────────────────────────────────────────────────────────

public class ServicioAutenticacion : IServicioAutenticacion
{
    // Con el backend real el código llega al correo de verdad: no hay código simulado que mostrar.
    public bool EsModoPrueba => false;
    public string? CodigoSimuladoRegistro => null;
    public string? CodigoSimuladoRecuperacion => null;

    // Dirección del backend (debe terminar en "/"):
    //   • Celular físico (misma red Wi-Fi que el PC): http://192.168.0.103   (la IPv4 que muestra "ipconfig")
    //   • Emulador de Android:                        http://10.0.2.2:5185/api/
    // Con http hay que permitir tráfico sin cifrar (ya está en AndroidManifest.xml); en producción usa https.
    private const string UrlBase = "http://192.168.0.104:5185/api/";

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(UrlBase),
        Timeout = TimeSpan.FromSeconds(15)
    };
   
    // Usuario con la sesión abierta (null si nadie ha iniciado sesión).
    public Usuario? UsuarioActual { get; private set; }

    // Dónde se guarda el refresh token para que la sesión sobreviva al cerrar la app (la app MAUI lo pone al arrancar,
    // ver Mobile.App/AlmacenSesionSeguro.cs). Si es null la sesión vive solo en memoria.
    public IAlmacenSesion? Almacen { get; set; }

    // Tokens de la sesión (solo en memoria; ver nota 3).
    private string _accessToken = "";
    private string _refreshToken = "";

    // Evita que dos peticiones renueven la sesión al mismo tiempo: el refresh token es de un solo uso.
    private readonly SemaphoreSlim _renovando = new(1, 1);

    // Se dispara cuando la renovación falla porque el refresh token venció o fue revocado: la app debe ir a Iniciar sesión.
    public event Action? SesionExpirada;

    // Rutas que no llevan el Bearer ni intentan renovar la sesión cuando responden 401 (un 401 ahí significa "datos incorrectos").
    private static readonly HashSet<string> RutasSinSesion = new(StringComparer.OrdinalIgnoreCase)
    {
        "usuarios", "usuarios/iniciar-sesion", "verificar-correo", "reenviar-codigo", "cancelar-registro",
        "olvide-clave", "validar-codigo", "restablecer-clave",
        "renovar-sesion", "cerrar-sesion"
    };

    // ── Estado de cada flujo (cada uno tiene su propio correo: no se mezclan) ──
    // REGISTRO: correo con el que se está registrando el usuario mientras escribe el código (pantalla VerificarCorreo).
    public string CorreoRegistro { get; private set; } = "";

    // RECUPERAR CLAVE: correo al que se envió el código (pantallas CodigoRecuperacion y NuevaClave).
    // BACKEND: _codigoValidado es el código de 6 dígitos ya comprobado, que se reenvía al cambiar la clave.
    // Cuando el backend entregue un TOKEN de restablecimiento (nota 2), este campo pasará a guardar el token.
    public string CorreoRecuperacion { get; private set; } = "";
    private string _codigoValidado = "";

    public void CerrarSesion()
    {
        var refresco = _refreshToken;
        LimpiarSesion();

        // Se avisa al servidor para que revoque el refresh token. Si no hay red no pasa nada grave: vence solo.
        if (refresco != "")
            _ = Task.Run(() => PostAsync<object>("cerrar-sesion", new { refreshToken = refresco }, leerCuerpo: false));
    }

    private async Task EstablecerSesionAsync(RespuestaLogin datos)
    {
        _accessToken = datos.AccessToken;
        _refreshToken = datos.RefreshToken;
        UsuarioActual = datos.ComoUsuario();

        // El refresh token cambia en cada renovación (rotación): siempre se guarda el más reciente.
        if (Almacen is not null)
            await Almacen.GuardarAsync(datos.RefreshToken);
    }

    private void LimpiarSesion()
    {
        _accessToken = "";
        _refreshToken = "";
        UsuarioActual = null;
        Almacen?.Borrar();
    }

    // ───────────────────────── Inicio de sesión ─────────────────────────

    public async Task<Resultado> IniciarSesionAsync(string correo, string clave)
    {
        var (resultado, datos) = await PostAsync<RespuestaLogin>("usuarios/iniciar-sesion", new { correo, clave });

        if (resultado.Exito)
        {
            if (datos is null)
                return new Resultado(false, "Respuesta inesperada del servidor.");

            await EstablecerSesionAsync(datos);
        }

        return resultado;
    }

    // Al abrir la app: si quedó un refresh token guardado, se cambia por un par nuevo y la sesión continúa
    // sin pedir la clave. true = sesión restaurada. false = no había sesión guardada, venció (401: se borra)
    // o no hay red (en ese caso el token se conserva para el próximo intento).
    public async Task<bool> RestaurarSesionAsync()
    {
        if (UsuarioActual is not null)
            return true;
        if (Almacen is null)
            return false;

        var guardado = await Almacen.LeerAsync();
        if (string.IsNullOrWhiteSpace(guardado))
            return false;

        _refreshToken = guardado;
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        return await RenovarTokensAsync(_accessToken, limite.Token);
    }

    // ───────────────────────── Registro + verificación del correo ─────────────────────────
    // Pantallas: Registro → VerificarCorreo.

    public async Task<Resultado> RegistrarAsync(string nombre, string cedula, string correo, string clave, string confirmarClave)
    {
        var (resultado, _) = await PostAsync("usuarios",
            new { nombreCompleto = nombre, cedula, correo, clave, confirmarClave });

        // Datos aceptados: el backend ya envió el código al correo (la cuenta aún no está verificada).
        // Se guarda el correo para que la pantalla VerificarCorreo lo verifique.
        if (resultado.Exito)
            CorreoRegistro = correo;

        return resultado;
    }

    // VerificarCorreo → "Verificar código": si es correcto, el backend AHORA crea la cuenta.
    public async Task<Resultado> VerificarCorreoAsync(string codigo)
    {
        var (resultado, _) = await PostAsync("verificar-correo", new { correo = CorreoRegistro, codigo });

        if (resultado.Exito)
            CorreoRegistro = "";

        return resultado;
    }

    // VerificarCorreo → "Reenviar código": código nuevo para la cuenta sin verificar.
    public async Task<Resultado> ReenviarCodigoRegistroAsync()
    {
        var (resultado, _) = await PostAsync("reenviar-codigo", new { correo = CorreoRegistro });
        return resultado;
    }

    // El usuario retrocedió desde VerificarCorreo: el backend borra la cuenta sin verificar.
    // Si no hay red no pasa nada grave: la cuenta sin verificar caduca sola en el servidor.
    public async Task CancelarRegistroAsync()
    {
        if (CorreoRegistro != "")
            await PostAsync("cancelar-registro", new { correo = CorreoRegistro });

        CorreoRegistro = "";   // limpia el flujo
    }

    // ───────────────────────── Recuperar contraseña ─────────────────────────
    // Pantallas: OlvidoClave → CodigoRecuperacion → NuevaClave.

    // OlvidoClave → "Enviar código".
    public async Task<Resultado> SolicitarRecuperacionAsync(string correo)
    {
        var (resultado, _) = await PostAsync("olvide-clave", new { correo });

        if (resultado.Exito)
        {
            CorreoRecuperacion = correo;
            _codigoValidado = "";
        }

        return resultado;
    }

    // CodigoRecuperacion → "Verificar código": solo comprueba el código (no lo gasta).
    public async Task<Resultado> ValidarCodigoRecuperacionAsync(string codigo)
    {
        var (resultado, _) = await PostAsync("validar-codigo", new { correo = CorreoRecuperacion, codigo });

        if (resultado.Exito)
            _codigoValidado = codigo;            // se reenvía al cambiar la clave

        return resultado;
    }

    // CodigoRecuperacion → "Reenviar código": vuelve a pedir el código de recuperación.
    public async Task<Resultado> ReenviarCodigoRecuperacionAsync()
    {
        var (resultado, _) = await PostAsync("olvide-clave", new { correo = CorreoRecuperacion });
        return resultado;
    }

    // NuevaClave → "Guardar contraseña": cambia la clave y gasta el código.
    public async Task<Resultado> RestablecerClaveAsync(string clave)
    {
        var (resultado, _) = await PostAsync("restablecer-clave",
            new { correo = CorreoRecuperacion, codigo = _codigoValidado, clave });

        if (resultado.Exito)
        {
            CorreoRecuperacion = "";             // limpia el flujo
            _codigoValidado = "";
        }

        return resultado;
    }

    // ───────────────────────── Utilidades ─────────────────────────

    // Único lugar que habla con la red: manda el JSON, lee la respuesta y traduce errores a texto.
    // Aquí (vía EnviarAsync) se agrega "Authorization: Bearer <accessToken>" y se renueva la sesión si vence.
    private async Task<(Resultado Resultado, Usuario? Usuario)> PostAsync(
        string ruta,
        object datos,
        bool leerUsuario = false)
        => await PostAsync<Usuario>(ruta, datos, leerUsuario);

    // Manda el POST con el Bearer (si hay sesión). Si el servidor responde 401 (access token vencido), renueva la sesión
    // UNA vez con el refresh token y repite la petición.
    private async Task<HttpResponseMessage> EnviarAsync(string ruta, object datos)
    {
        var accessUsado = _accessToken;
        var respuesta = await EnviarUnaVezAsync(ruta, datos);

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized
            && accessUsado != ""
            && !RutasSinSesion.Contains(ruta)
            && await RenovarTokensAsync(accessUsado))
        {
            respuesta.Dispose();
            respuesta = await EnviarUnaVezAsync(ruta, datos);
        }

        return respuesta;
    }

    private async Task<HttpResponseMessage> EnviarUnaVezAsync(string ruta, object datos)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, ruta)
        {
            Content = JsonContent.Create(datos, datos.GetType())
        };

        if (_accessToken != "" && !RutasSinSesion.Contains(ruta))
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        return await _http.SendAsync(peticion);
    }

    // Cambia el refresh token por un par nuevo. accessUsado es el access token que acaba de fallar: si otra petición
    // ya renovó la sesión mientras esta esperaba, no se vuelve a renovar (el refresh token solo se puede usar una vez).
    private async Task<bool> RenovarTokensAsync(string accessUsado, CancellationToken ct = default)
    {
        await _renovando.WaitAsync();
        try
        {
            if (_accessToken != accessUsado)
                return _accessToken != "";

            if (_refreshToken == "")
                return false;

            using var respuesta = await _http.PostAsJsonAsync("renovar-sesion", new { refreshToken = _refreshToken }, ct);

            if (respuesta.IsSuccessStatusCode)
            {
                var datos = await respuesta.Content.ReadFromJsonAsync<RespuestaLogin>();
                if (datos is null)
                    return false;

                await EstablecerSesionAsync(datos);
                return true;
            }

            // 401 = el refresh token venció o fue revocado: la sesión terminó y hay que iniciar sesión otra vez.
            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            {
                LimpiarSesion();
                SesionExpirada?.Invoke();
            }

            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"EXCEPCIÓN AL RENOVAR LA SESIÓN: {ex}");
            return false;
        }
        finally
        {
            _renovando.Release();
        }
    }

    // Igual que el de arriba pero leyendo la respuesta como cualquier tipo T.
    private async Task<(Resultado Resultado, T? Datos)> PostAsync<T>(
        string ruta,
        object datos,
        bool leerCuerpo = true) where T : class
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"POST: {ruta}");

            using var respuesta = await EnviarAsync(ruta, datos);

            var contenido = await respuesta.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine(
                $"HTTP STATUS: {(int)respuesta.StatusCode}");

            System.Diagnostics.Debug.WriteLine(
                $"RESPUESTA API: {contenido}");

            if (respuesta.IsSuccessStatusCode)
            {
                T? resultado = leerCuerpo
                    ? System.Text.Json.JsonSerializer.Deserialize<T>(
                        contenido,
                        new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        })
                    : null;

                return (new Resultado(true, "OK"), resultado);
            }

            ErrorApi? error = null;

            try
            {
                error = System.Text.Json.JsonSerializer.Deserialize<ErrorApi>(
                    contenido,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
            }
            catch (JsonException ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"ERROR AL INTERPRETAR RESPUESTA: {ex}");
            }

            return (
                new Resultado(
                    false,
                    error?.Detail ?? $"Error HTTP {(int)respuesta.StatusCode}",
                    error?.PendienteVerificar ?? false
                ),
                null
            );
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"EXCEPCIÓN EN POST: {ex}");

            return (
                new Resultado(
                    false,
                    "No se pudo conectar con el servidor. Revisa tu conexión."
                ),
                null
            );
        }
    }
}