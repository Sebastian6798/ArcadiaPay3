namespace Mobile.Client.Models;

// Forma del error que devuelve la API (ProblemDetails): "detail" es el texto para el usuario.
public record ErrorApi(string? Detail, bool PendienteVerificar = false);
