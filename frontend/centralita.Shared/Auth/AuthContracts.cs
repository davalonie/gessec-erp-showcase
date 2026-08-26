namespace Centralita.Shared.Auth;

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string? Token, bool CambiarContrasena);

public sealed record ChangePasswordRequest(string NuevaContrasena);

public sealed record ResultadoLogin(string Token, bool CambiarContrasena);
