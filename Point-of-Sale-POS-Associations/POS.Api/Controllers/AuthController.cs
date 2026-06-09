using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using POS.Api.Security;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    private readonly JwtTokenService _tokens;

    public AuthController(SqlConnectionFactory connections, JwtTokenService tokens)
    {
        _connections = connections;
        _tokens = tokens;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public ActionResult<ApiResponse<LoginResponse>> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Usuario) || string.IsNullOrWhiteSpace(request.Contrasena))
            return Fail<LoginResponse>("Ingrese usuario y contrasena.");

        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idUsuario, nombre, rol FROM dbo.usuario WHERE nombre = @usuario AND contrasena = @contrasena", connection);
        command.Parameters.AddWithValue("@usuario", request.Usuario.Trim());
        command.Parameters.AddWithValue("@contrasena", PasswordHasher.Hash(request.Contrasena));

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return Unauthorized(ApiResponse<LoginResponse>.Fail("Usuario o contrasena incorrectos."));

        var id = Convert.ToInt32(reader["idUsuario"]);
        var nombre = reader["nombre"].ToString() ?? string.Empty;
        var rol = reader["rol"].ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(rol))
            return Unauthorized(ApiResponse<LoginResponse>.Fail("El usuario no tiene rol asignado."));

        return OkResponse(new LoginResponse(id, nombre, rol, _tokens.CreateToken(id, nombre, rol)), "Login correcto.");
    }

    [HttpPost("refresh")]
    public ActionResult<ApiResponse<object>> Refresh() =>
        OkResponse<object>(new { Token = _tokens.CreateToken(CurrentUserId, CurrentUserName, User.IsInRole("Administrador") ? "Administrador" : "Anfitrion") }, "Token renovado.");

    [HttpGet("me")]
    public ActionResult<ApiResponse<object>> Me() =>
        OkResponse<object>(new { IdUsuario = CurrentUserId, Nombre = CurrentUserName, Roles = User.Claims.Where(c => c.Type.EndsWith("role")).Select(c => c.Value) });
}
