namespace POS.Api.DTOs;

public sealed record LoginRequest(string Usuario, string Contrasena);
public sealed record LoginResponse(int IdUsuario, string Nombre, string Rol, string Token);
