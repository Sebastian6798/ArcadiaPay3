namespace Mobile.Client.Services;

// Guarda el refresh token en el dispositivo. Mobile.Client no conoce MAUI, así que la app implementa esto
// con SecureStorage (Mobile.App/AlmacenSesionSeguro.cs) y se lo entrega al servicio al arrancar.
public interface IAlmacenSesion
{
    Task<string?> LeerAsync();
    Task GuardarAsync(string refreshToken);
    void Borrar();
}
