using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/saldo-cliente")]
public sealed class SaldoClienteController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public SaldoClienteController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet("{clienteId:int}")]
    public ActionResult<ApiResponse<object>> Get(int clienteId)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idCliente,nombre,saldo,limite_consumo FROM dbo.cliente WHERE idCliente=@id", connection);
        command.Parameters.AddWithValue("@id", clienteId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return NotFound(ApiResponse<object>.Fail("Cliente no encontrado."));
        return OkResponse<object>(new { IdCliente = reader["idCliente"], Nombre = reader["nombre"], Saldo = reader["saldo"], LimiteConsumo = reader["limite_consumo"] });
    }
}
