namespace Mobile.Client.Models;

// Datos del usuario que tiene la sesión abierta (los nombres coinciden con el JSON de la API).
// Rol: "Cliente" (el que se registra desde la app) o "Administrador" (lo crea el backend).
public record Usuario(string NombreCompleto, string Cedula, string Correo, string Rol = "Cliente");
