using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using POS.Api.Security;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/usuarios")]
[Authorize(Roles = "Administrador")]
public sealed class UsuariosController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public UsuariosController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet]
    public ActionResult<ApiResponse<IReadOnlyList<UsuarioDto>>> Get()
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idUsuario,nombre,rol FROM dbo.usuario ORDER BY nombre", connection);
        return OkResponse<IReadOnlyList<UsuarioDto>>(ReadUsuarios(command));
    }

    [HttpGet("{id:int}")]
    public ActionResult<ApiResponse<UsuarioDto>> GetById(int id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idUsuario,nombre,rol FROM dbo.usuario WHERE idUsuario=@id", connection);
        command.Parameters.AddWithValue("@id", id);
        var user = ReadUsuarios(command).FirstOrDefault();
        return user is null ? NotFound(ApiResponse<UsuarioDto>.Fail("Usuario no encontrado.")) : OkResponse(user);
    }

    [HttpPost]
    public ActionResult<ApiResponse<object>> Create(UsuarioRequest request)
    {
        Validate(request);
        using var connection = _connections.CreateOpenConnection();
        EnsureNombreDisponible(connection, request.Nombre, null);
        using var command = new SqlCommand("INSERT INTO dbo.usuario (nombre,contrasena,rol) OUTPUT INSERTED.idUsuario VALUES (@n,@p,@r)", connection);
        command.Parameters.AddWithValue("@n", request.Nombre.Trim());
        command.Parameters.AddWithValue("@p", PasswordHasher.Hash(request.Contrasena));
        command.Parameters.AddWithValue("@r", request.Rol.Trim());
        var id = Convert.ToInt32(command.ExecuteScalar());
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<object>.Ok(new { IdUsuario = id }, "Usuario creado."));
    }

    [HttpPut("{id:int}")]
    public ActionResult<ApiResponse> Update(int id, UsuarioRequest request)
    {
        Validate(request);
        using var connection = _connections.CreateOpenConnection();
        EnsureNombreDisponible(connection, request.Nombre, id);
        using var command = new SqlCommand("UPDATE dbo.usuario SET nombre=@n, contrasena=@p, rol=@r WHERE idUsuario=@id", connection);
        command.Parameters.AddWithValue("@n", request.Nombre.Trim());
        command.Parameters.AddWithValue("@p", PasswordHasher.Hash(request.Contrasena));
        command.Parameters.AddWithValue("@r", request.Rol.Trim());
        command.Parameters.AddWithValue("@id", id);
        return command.ExecuteNonQuery() == 0 ? NotFound(ApiResponse.Fail("Usuario no encontrado.")) : OkResponse("Usuario actualizado.");
    }

    [HttpPatch("{id:int}/activar")]
    public ActionResult<ApiResponse> Activar(int id) =>
        BadRequest(ApiResponse.Fail("La tabla dbo.usuario no tiene columna de estado activo. Requiere una fase SQL antes de activar/desactivar usuarios."));

    [HttpPatch("{id:int}/desactivar")]
    public ActionResult<ApiResponse> Desactivar(int id) =>
        BadRequest(ApiResponse.Fail("La tabla dbo.usuario no tiene columna de estado activo. Requiere una fase SQL antes de activar/desactivar usuarios."));

    private static void Validate(UsuarioRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Nombre)) throw new InvalidOperationException("El nombre de usuario es obligatorio.");
        if (string.IsNullOrWhiteSpace(request.Contrasena)) throw new InvalidOperationException("La contrasena es obligatoria.");
        if (request.Rol is not ("Administrador" or "Anfitrion")) throw new InvalidOperationException("Rol no permitido.");
    }

    private static void EnsureNombreDisponible(SqlConnection connection, string nombre, int? id)
    {
        using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.usuario WHERE nombre=@n AND (@id IS NULL OR idUsuario<>@id)", connection);
        command.Parameters.AddWithValue("@n", nombre.Trim());
        command.Parameters.AddWithValue("@id", (object?)id ?? DBNull.Value);
        if (Convert.ToInt32(command.ExecuteScalar()) > 0) throw new InvalidOperationException("El nombre de usuario ya existe.");
    }

    private static List<UsuarioDto> ReadUsuarios(SqlCommand command)
    {
        var rows = new List<UsuarioDto>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new UsuarioDto(Convert.ToInt32(reader["idUsuario"]), reader["nombre"].ToString() ?? "", reader["rol"].ToString() ?? "", true));
        return rows;
    }
}
