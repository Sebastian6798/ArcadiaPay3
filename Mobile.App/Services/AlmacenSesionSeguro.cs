using Mobile.Client.Services;

namespace Mobile.App;

// Guarda el refresh token en el almacén cifrado del teléfono (Keystore en Android, Keychain en iOS).
// Nunca se guarda la clave del usuario ni el access token (ese vive solo en memoria y dura 15 minutos).
public class AlmacenSesionSeguro : IAlmacenSesion
{
    private const string Llave = "arcadia_refresh_token";

    public async Task<string?> LeerAsync()
    {
        try
        {
            return await SecureStorage.Default.GetAsync(Llave);
        }
        catch (Exception ex)
        {
            // Almacén ilegible (p. ej. llaves de Android invalidadas): se descarta y el usuario inicia sesión de nuevo.
            System.Diagnostics.Debug.WriteLine($"NO SE PUDO LEER LA SESIÓN GUARDADA: {ex}");
            Borrar();
            return null;
        }
    }

    public async Task GuardarAsync(string refreshToken)
    {
        try
        {
            await SecureStorage.Default.SetAsync(Llave, refreshToken);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"NO SE PUDO GUARDAR LA SESIÓN: {ex}");
        }
    }

    public void Borrar()
    {
        try
        {
            SecureStorage.Default.Remove(Llave);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"NO SE PUDO BORRAR LA SESIÓN GUARDADA: {ex}");
        }
    }
}
