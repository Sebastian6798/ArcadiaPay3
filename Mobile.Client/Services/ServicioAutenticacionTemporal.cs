using System.Net.Mail;
using System.Security.Cryptography;
using Mobile.Client.Models;

namespace Mobile.Client.Services;

// ─────────────────────────────────────────────────────────────────────────────
// SERVICIO TEMPORAL (SIN BACKEND) · solo para probar las vistas
//
// Hace lo mismo que la API real, pero TODO vive en la memoria del teléfono:
//   • NO hay base de datos: las cuentas que se registran se pierden al cerrar la app (la cuenta demo siempre existe).
//   • NO se envía ningún correo: el código de 6 dígitos se genera de verdad (aleatorio, vence a los 10 minutos,
//     5 intentos) pero se MUESTRA en la pantalla de código ("Modo prueba") y en la ventana de depuración.
//   • Las claves se guardan en claro en memoria porque es solo una maqueta: NUNCA usar esto en producción.
//
// Los mensajes de error son los mismos que devuelve el backend, así las pantallas se prueban con su
// comportamiento real: campos inválidos, cédula/correo duplicados, código incorrecto o vencido, reenvío muy
// seguido, correo sin verificar y bloqueo de la cuenta tras 5 claves incorrectas.
//
// CUENTA DEMO (ya verificada):   cliente@arcadia.test   ·   Arcadia123
//
// Para volver al backend real basta cambiar UsarServicioTemporal a false en MauiProgram.cs.
// ─────────────────────────────────────────────────────────────────────────────
public class ServicioAutenticacionTemporal : IServicioAutenticacion
{
    // Cuenta de prueba que existe desde que arranca la app.
    public const string CorreoDemo = "cliente@arcadia.test";
    public const string ClaveDemo = "Arcadia123";

    // ── Reglas de la simulación (las mismas del backend; cámbialas para probar otros casos) ──
    private const int LongitudCodigo = 6;                                         // debe coincidir con las pantallas de código
    private const int MaxIntentosCodigo = 5;                                      // fallos antes de invalidar el código
    private const int MaxFallosLogin = 5;                                         // claves malas antes de bloquear la cuenta
    private const int ClaveMin = 8;
    private const int ClaveMax = 64;
    private static readonly TimeSpan Latencia = TimeSpan.FromMilliseconds(600);   // simula el tiempo de la red
    private static readonly TimeSpan VigenciaCodigo = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan EsperaReenvio = TimeSpan.FromSeconds(20);    // mínimo entre dos códigos
    private static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    // ── "Base de datos" en memoria ──
    private sealed class Cuenta
    {
        public string NombreCompleto { get; set; } = "";
        public string Cedula { get; set; } = "";
        public string Correo { get; set; } = "";          // como lo escribió el usuario
        public string Clave { get; set; } = "";
        public bool Verificado { get; set; }               // false hasta escribir el código del correo
        public int FallosLogin { get; set; }
        public DateTime? BloqueadoHasta { get; set; }
    }

    private sealed class CodigoEmitido
    {
        public string Codigo { get; init; } = "";
        public DateTime Emitido { get; init; }
        public DateTime Expira { get; init; }
        public int Intentos { get; set; }
    }

    // Todas las tablas se tocan dentro de lock(_candado): así dos toques seguidos no dejan los datos a medias.
    private readonly object _candado = new();
    private readonly Dictionary<string, Cuenta> _cuentas = new();                       // clave = correo en minúsculas
    private readonly Dictionary<string, CodigoEmitido> _codigosRegistro = new();        // código de verificación de correo
    private readonly Dictionary<string, CodigoEmitido> _codigosRecuperacion = new();    // código de recuperar clave

    public ServicioAutenticacionTemporal()
    {
        _cuentas[CorreoDemo] = new Cuenta
        {
            NombreCompleto = "Cliente Demo",
            Cedula = "12345678",
            Correo = CorreoDemo,
            Clave = ClaveDemo,
            Verificado = true
        };
    }

    // ── Estado que exige IServicioAutenticacion ──
    public Usuario? UsuarioActual { get; private set; }
    public IAlmacenSesion? Almacen { get; set; }      // no se usa: la sesión temporal no se guarda en el teléfono

#pragma warning disable CS0067   // este servicio nunca expira la sesión, pero el contrato exige el evento
    public event Action? SesionExpirada;
#pragma warning restore CS0067

    public bool EsModoPrueba => true;

    public string CorreoRegistro { get; private set; } = "";
    public string CorreoRecuperacion { get; private set; } = "";
    private string _codigoValidado = "";              // código de recuperación ya comprobado (se reenvía al cambiar la clave)

    // El "correo" que no se envía: la pantalla lee el código vigente de aquí.
    public string? CodigoSimuladoRegistro
    {
        get { lock (_candado) return _codigosRegistro.TryGetValue(Normalizar(CorreoRegistro), out var c) ? c.Codigo : null; }
    }

    public string? CodigoSimuladoRecuperacion
    {
        get { lock (_candado) return _codigosRecuperacion.TryGetValue(Normalizar(CorreoRecuperacion), out var c) ? c.Codigo : null; }
    }

    // ───────────────────────── Inicio de sesión ─────────────────────────

    public async Task<Resultado> IniciarSesionAsync(string correo, string clave)
    {
        await Simular();

        lock (_candado)
        {
            // Mismo mensaje si el correo no existe o la clave está mal: no se revela cuál de los dos falló.
            const string Invalidas = "Correo o contraseña incorrectos.";

            if (!_cuentas.TryGetValue(Normalizar(correo), out var cuenta))
                return Error(Invalidas);

            // 1) ¿Cuenta bloqueada por demasiados intentos?
            if (cuenta.BloqueadoHasta is { } hasta && hasta > DateTime.UtcNow)
                return Error(MensajeBloqueo(hasta));

            // 2) Clave: cada fallo se cuenta; al llegar al máximo la cuenta se bloquea.
            if (cuenta.Clave != clave)
            {
                cuenta.FallosLogin++;
                if (cuenta.FallosLogin >= MaxFallosLogin)
                {
                    cuenta.FallosLogin = 0;
                    cuenta.BloqueadoHasta = DateTime.UtcNow + DuracionBloqueo;
                    return Error(MensajeBloqueo(cuenta.BloqueadoHasta.Value));
                }
                return Error(Invalidas);
            }

            // 3) Clave correcta pero correo sin verificar: no puede entrar todavía.
            // Para poder probar la pantalla VerificarCorreo desde aquí, se "envía" un código nuevo y se deja listo el
            // correo a verificar: la pantalla de inicio de sesión lleva al usuario directo a escribirlo.
            if (!cuenta.Verificado)
            {
                Emitir(_codigosRegistro, Normalizar(cuenta.Correo), "verificación de correo");
                CorreoRegistro = cuenta.Correo;
                return Error("Debes verificar tu correo antes de iniciar sesión.", pendienteVerificar: true);
            }

            // 4) Todo bien: se reinician los fallos y se abre la sesión (solo en memoria).
            cuenta.FallosLogin = 0;
            cuenta.BloqueadoHasta = null;
            UsuarioActual = new Usuario(cuenta.NombreCompleto, cuenta.Cedula, cuenta.Correo, "Cliente");
            return Ok();
        }
    }

    // El servicio temporal no guarda la sesión al cerrar la app: siempre se empieza en el inicio de sesión.
    public Task<bool> RestaurarSesionAsync()
    {
        Almacen?.Borrar();   // por si quedó un refresh token de una prueba con el backend real
        return Task.FromResult(UsuarioActual is not null);
    }

    public void CerrarSesion()
    {
        UsuarioActual = null;
        Almacen?.Borrar();
    }

    // ───────────────────────── Registro + verificación del correo ─────────────────────────

    public async Task<Resultado> RegistrarAsync(string nombre, string cedula, string correo, string clave, string confirmarClave)
    {
        await Simular();

        nombre = (nombre ?? "").Trim();
        cedula = (cedula ?? "").Trim();
        correo = (correo ?? "").Trim();
        clave ??= "";

        // El backend vuelve a validar todo aunque la pantalla ya lo haya hecho: aquí también.
        if (nombre.Length < 3)
            return Error("Escribe tu nombre completo.");
        if (cedula.Length < 6 || cedula.Length > 11 || !cedula.All(char.IsDigit))
            return Error("La cédula debe tener solo números (entre 6 y 11 dígitos).");
        if (!CorreoValido(correo))
            return Error("Escribe un correo válido.");
        if (clave.Length < ClaveMin || clave.Length > ClaveMax)
            return Error($"La contraseña debe tener entre {ClaveMin} y {ClaveMax} caracteres.");
        if (clave != confirmarClave)
            return Error("Las contraseñas no coinciden.");

        var llave = Normalizar(correo);

        lock (_candado)
        {
            // Una cuenta SIN verificar con la misma cédula o correo es un registro abandonado: se descarta
            // (así libera sus datos, igual que la limpieza automática del backend).
            var abandonadas = _cuentas
                .Where(p => !p.Value.Verificado && (p.Value.Cedula == cedula || p.Key == llave))
                .Select(p => p.Key)
                .ToList();
            foreach (var k in abandonadas)
            {
                _cuentas.Remove(k);
                _codigosRegistro.Remove(k);
            }

            if (_cuentas.Values.Any(c => c.Cedula == cedula))
                return Error("Ya existe un usuario con esa cédula.");
            if (_cuentas.ContainsKey(llave))
                return Error("Ya existe un usuario con ese correo.");

            // Se crea la cuenta SIN verificar y se "envía" el código.
            _cuentas[llave] = new Cuenta { NombreCompleto = nombre, Cedula = cedula, Correo = correo, Clave = clave };
            Emitir(_codigosRegistro, llave, "verificación de correo");
            CorreoRegistro = correo;
            return Ok();
        }
    }

    public async Task<Resultado> VerificarCorreoAsync(string codigo)
    {
        await Simular();

        lock (_candado)
        {
            var llave = Normalizar(CorreoRegistro);

            if (!_cuentas.TryGetValue(llave, out var cuenta) || cuenta.Verificado)
                return Error("Tu registro venció. Vuelve a registrarte.");

            var error = ComprobarCodigo(_codigosRegistro, llave, codigo, consumir: true);
            if (error is not null)
                return Error(error);

            cuenta.Verificado = true;   // desde ahora puede iniciar sesión
            CorreoRegistro = "";
            return Ok();
        }
    }

    public async Task<Resultado> ReenviarCodigoRegistroAsync()
    {
        await Simular();

        lock (_candado)
        {
            var llave = Normalizar(CorreoRegistro);

            if (!_cuentas.TryGetValue(llave, out var cuenta) || cuenta.Verificado)
                return Error("Tu registro venció. Vuelve a registrarte.");

            _codigosRegistro.TryGetValue(llave, out var previo);
            var espera = SegundosDeEspera(previo);
            if (espera > 0)
                return Error($"Espera {espera} segundos para pedir otro código.");

            Emitir(_codigosRegistro, llave, "verificación de correo");
            return Ok();
        }
    }

    // El usuario retrocedió desde VerificarCorreo: se borra la cuenta sin verificar (no queda ningún dato).
    public Task CancelarRegistroAsync()
    {
        lock (_candado)
        {
            var llave = Normalizar(CorreoRegistro);
            if (_cuentas.TryGetValue(llave, out var cuenta) && !cuenta.Verificado)
                _cuentas.Remove(llave);
            _codigosRegistro.Remove(llave);
            CorreoRegistro = "";
        }
        return Task.CompletedTask;
    }

    // ───────────────────────── Recuperar contraseña ─────────────────────────

    public async Task<Resultado> SolicitarRecuperacionAsync(string correo)
    {
        await Simular();

        correo = (correo ?? "").Trim();
        if (!CorreoValido(correo))
            return Error("Escribe un correo válido.");

        lock (_candado)
        {
            var llave = Normalizar(correo);

            // Igual que el backend: la respuesta es la misma exista o no la cuenta (no revela qué correos están
            // registrados). Solo se emite el código si la cuenta existe y ya verificó su correo.
            if (_cuentas.TryGetValue(llave, out var cuenta) && cuenta.Verificado)
            {
                _codigosRecuperacion.TryGetValue(llave, out var previo);
                var espera = SegundosDeEspera(previo);
                if (espera > 0)
                    return Error($"Espera {espera} segundos para pedir otro código.");

                Emitir(_codigosRecuperacion, llave, "recuperación de clave");
            }

            CorreoRecuperacion = correo;
            _codigoValidado = "";
            return Ok();
        }
    }

    // Solo comprueba el código (no lo gasta): lo gasta RestablecerClaveAsync.
    public async Task<Resultado> ValidarCodigoRecuperacionAsync(string codigo)
    {
        await Simular();

        lock (_candado)
        {
            var error = ComprobarCodigo(_codigosRecuperacion, Normalizar(CorreoRecuperacion), codigo, consumir: false);
            if (error is not null)
                return Error(error);

            _codigoValidado = codigo;
            return Ok();
        }
    }

    public Task<Resultado> ReenviarCodigoRecuperacionAsync() => SolicitarRecuperacionAsync(CorreoRecuperacion);

    public async Task<Resultado> RestablecerClaveAsync(string clave)
    {
        await Simular();

        clave ??= "";
        if (clave.Length < ClaveMin || clave.Length > ClaveMax)
            return Error($"La contraseña debe tener entre {ClaveMin} y {ClaveMax} caracteres.");

        lock (_candado)
        {
            var llave = Normalizar(CorreoRecuperacion);

            // Se vuelve a comprobar el código y esta vez sí se gasta (un solo uso).
            var error = ComprobarCodigo(_codigosRecuperacion, llave, _codigoValidado, consumir: true);
            if (error is not null)
                return Error(error);

            if (!_cuentas.TryGetValue(llave, out var cuenta))
                return Error("El código venció. Pide uno nuevo.");

            // Clave nueva: también se quita el bloqueo por intentos fallidos.
            cuenta.Clave = clave;
            cuenta.FallosLogin = 0;
            cuenta.BloqueadoHasta = null;

            CorreoRecuperacion = "";
            _codigoValidado = "";
            return Ok();
        }
    }

    // ───────────────────────── Utilidades ─────────────────────────

    private static Task Simular() => Task.Delay(Latencia);

    private static Resultado Ok() => new(true, "OK");

    private static Resultado Error(string mensaje, bool pendienteVerificar = false) => new(false, mensaje, pendienteVerificar);

    // El correo se compara siempre recortado y en minúsculas ("Ana@Mail.com " = "ana@mail.com").
    private static string Normalizar(string? correo) => (correo ?? "").Trim().ToLowerInvariant();

    private static bool CorreoValido(string correo) => MailAddress.TryCreate(correo, out _) && correo.Contains('.');

    private static string MensajeBloqueo(DateTime hastaUtc)
    {
        var minutos = Math.Max(1, (int)Math.Ceiling((hastaUtc - DateTime.UtcNow).TotalMinutes));
        return $"Cuenta bloqueada por demasiados intentos. Intenta de nuevo en {minutos} minuto{(minutos == 1 ? "" : "s")}.";
    }

    // Código de 6 dígitos con un generador criptográficamente seguro (igual que el backend; no usa Random).
    private static string GenerarCodigo() =>
        RandomNumberGenerator.GetInt32(0, (int)Math.Pow(10, LongitudCodigo)).ToString($"D{LongitudCodigo}");

    // "Envía" un código: lo guarda (reemplaza al anterior, que deja de servir) y lo escribe en la ventana de depuración.
    private static void Emitir(Dictionary<string, CodigoEmitido> almacen, string llave, string motivo)
    {
        var ahora = DateTime.UtcNow;
        var nuevo = new CodigoEmitido { Codigo = GenerarCodigo(), Emitido = ahora, Expira = ahora + VigenciaCodigo };
        almacen[llave] = nuevo;
        System.Diagnostics.Debug.WriteLine($"[SERVICIO TEMPORAL] Código de {motivo} para {llave}: {nuevo.Codigo}");
    }

    // Segundos que faltan para poder pedir otro código (0 = ya se puede).
    private static int SegundosDeEspera(CodigoEmitido? previo)
    {
        if (previo is null)
            return 0;
        var faltan = EsperaReenvio - (DateTime.UtcNow - previo.Emitido);
        return faltan > TimeSpan.Zero ? (int)Math.Ceiling(faltan.TotalSeconds) : 0;
    }

    // Comprueba un código escrito. Devuelve null si es correcto, o el mensaje de error para el usuario.
    // consumir = true lo gasta (un solo uso); false solo lo comprueba.
    private static string? ComprobarCodigo(Dictionary<string, CodigoEmitido> almacen, string llave, string? codigo, bool consumir)
    {
        if (!almacen.TryGetValue(llave, out var emitido) || emitido.Expira <= DateTime.UtcNow)
        {
            almacen.Remove(llave);
            return "El código venció. Pide uno nuevo.";
        }

        if (emitido.Codigo != (codigo ?? "").Trim())
        {
            emitido.Intentos++;

            if (emitido.Intentos >= MaxIntentosCodigo)
            {
                almacen.Remove(llave);
                return "Demasiados intentos fallidos. Pide un código nuevo.";
            }

            var quedan = MaxIntentosCodigo - emitido.Intentos;
            return $"Código incorrecto. Te quedan {quedan} intento{(quedan == 1 ? "" : "s")}.";
        }

        if (consumir)
            almacen.Remove(llave);

        return null;
    }
}
