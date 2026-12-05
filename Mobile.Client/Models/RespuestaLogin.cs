namespace Mobile.Client.Models;

// Respuesta del backend al iniciar sesión o renovar la sesión:
// los datos del usuario + los dos tokens (los nombres coinciden con el JSON de la API).
//   AccessToken  → JWT de vida corta; se manda en cada petición protegida (Authorization: Bearer ...).
//   RefreshToken → token de un solo uso; sirve para pedir un par nuevo cuando el AccessToken vence.
public record RespuestaLogin(
    string NombreCompleto,
    string Cedula,
    string Correo,
    string Rol,
    string AccessToken,
    DateTime AccessTokenExpiraEn,
    string RefreshToken,
    DateTime RefreshTokenExpiraEn)
{
    public Usuario ComoUsuario() => new(NombreCompleto, Cedula, Correo, Rol);
}
