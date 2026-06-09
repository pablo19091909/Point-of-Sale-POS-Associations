namespace POS.Api.DTOs;

public sealed record UsuarioDto(int IdUsuario, string Nombre, string Rol, bool Activo);
public sealed record UsuarioRequest(string Nombre, string Contrasena, string Rol);
