using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/clientes")]
public sealed class ClientesController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public ClientesController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet]
    public ActionResult<ApiResponse<IReadOnlyList<ClienteDto>>> Get([FromQuery] string? busqueda = null, [FromQuery] bool soloActivos = false)
    {
        using var connection = _connections.CreateOpenConnection();
        var sql = BaseSelect() + " WHERE (@soloActivos = 0 OR estado_empleado = N'Activo') AND (@q = '' OR LOWER(nombre) LIKE @like OR LOWER(COALESCE(codigo_empleado,'')) LIKE @like OR LOWER(COALESCE(cedula,'')) LIKE @like) ORDER BY nombre";
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@soloActivos", soloActivos ? 1 : 0);
        command.Parameters.AddWithValue("@q", string.IsNullOrWhiteSpace(busqueda) ? "" : busqueda.Trim().ToLowerInvariant());
        command.Parameters.AddWithValue("@like", $"%{(busqueda ?? string.Empty).Trim().ToLowerInvariant()}%");
        return OkResponse<IReadOnlyList<ClienteDto>>(ReadClientes(command));
    }

    [HttpGet("{id:int}")]
    public ActionResult<ApiResponse<ClienteDto>> GetById(int id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand(BaseSelect() + " WHERE idCliente = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        var cliente = ReadClientes(command).FirstOrDefault();
        return cliente is null ? NotFound(ApiResponse<ClienteDto>.Fail("Empleado/asociado no encontrado.")) : OkResponse(cliente);
    }

    [HttpPost]
    public ActionResult<ApiResponse<object>> Create(ClienteRequest request)
    {
        ValidateCliente(request);
        using var connection = _connections.CreateOpenConnection();
        EnsureCodigoDisponible(connection, request.CodigoEmpleado, null);
        using var command = new SqlCommand(@"
INSERT INTO dbo.cliente (nombre, saldo, comprobante, fecha_carga_saldo, codigo_empleado, cedula, departamento, puesto, correo, telefono, estado_empleado, fecha_ingreso, observaciones, limite_consumo)
OUTPUT INSERTED.idCliente
VALUES (@nombre, @saldo, @comprobante, @fecha, @codigo, @cedula, @departamento, @puesto, @correo, @telefono, @estado, @fechaIngreso, @observaciones, @limite);", connection);
        AddClienteParameters(command, request);
        var id = Convert.ToInt32(command.ExecuteScalar());
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<object>.Ok(new { IdCliente = id }, "Empleado/asociado creado."));
    }

    [HttpPut("{id:int}")]
    public ActionResult<ApiResponse> Update(int id, ClienteRequest request)
    {
        ValidateCliente(request);
        using var connection = _connections.CreateOpenConnection();
        EnsureCodigoDisponible(connection, request.CodigoEmpleado, id);
        using var command = new SqlCommand(@"
UPDATE dbo.cliente SET nombre=@nombre, saldo=@saldo, comprobante=@comprobante, fecha_carga_saldo=@fecha, codigo_empleado=@codigo,
cedula=@cedula, departamento=@departamento, puesto=@puesto, correo=@correo, telefono=@telefono, estado_empleado=@estado,
fecha_ingreso=@fechaIngreso, observaciones=@observaciones, limite_consumo=@limite
WHERE idCliente=@id;", connection);
        AddClienteParameters(command, request);
        command.Parameters.AddWithValue("@id", id);
        return command.ExecuteNonQuery() == 0 ? NotFound(ApiResponse.Fail("Empleado/asociado no encontrado.")) : OkResponse("Empleado/asociado actualizado.");
    }

    [HttpDelete("{id:int}")]
    public ActionResult<ApiResponse> Deactivate(int id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("UPDATE dbo.cliente SET estado_empleado=N'Inactivo' WHERE idCliente=@id", connection);
        command.Parameters.AddWithValue("@id", id);
        return command.ExecuteNonQuery() == 0 ? NotFound(ApiResponse.Fail("Empleado/asociado no encontrado.")) : OkResponse("Empleado/asociado desactivado.");
    }

    [HttpPost("{id:int}/cargar-saldo")]
    public ActionResult<ApiResponse> CargarSaldo(int id, CargarSaldoRequest request)
    {
        if (request.Monto <= 0) return BadRequest(ApiResponse.Fail("El monto debe ser mayor a cero."));
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("UPDATE dbo.cliente SET saldo = saldo + @monto, fecha_carga_saldo=@fecha WHERE idCliente=@id", connection);
        command.Parameters.AddWithValue("@monto", request.Monto);
        command.Parameters.AddWithValue("@fecha", DateTime.Today);
        command.Parameters.AddWithValue("@id", id);
        return command.ExecuteNonQuery() == 0 ? NotFound(ApiResponse.Fail("Empleado/asociado no encontrado.")) : OkResponse("Saldo cargado.");
    }

    [HttpGet("{id:int}/historial")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> Historial(int id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand(@"
SELECT factura, total, fecha, hora, metodo_pago, estado_corte, idCorte
FROM dbo.ventas WHERE cliente_id=@id ORDER BY fecha DESC, hora DESC;", connection);
        command.Parameters.AddWithValue("@id", id);
        var rows = new List<object>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new { Factura = reader["factura"], Total = reader["total"], Fecha = reader["fecha"], Hora = reader["hora"], MetodoPago = reader["metodo_pago"], EstadoCorte = reader["estado_corte"], IdCorte = reader["idCorte"] });
        return OkResponse<IReadOnlyList<object>>(rows);
    }

    private static string BaseSelect() => @"SELECT idCliente, nombre, saldo, comprobante, codigo_empleado, cedula, departamento, puesto, correo, telefono, estado_empleado, fecha_ingreso, observaciones, limite_consumo FROM dbo.cliente";

    private static List<ClienteDto> ReadClientes(SqlCommand command)
    {
        var items = new List<ClienteDto>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            items.Add(new ClienteDto(Convert.ToInt32(reader["idCliente"]), reader["nombre"].ToString() ?? "", Convert.ToDouble(reader["saldo"]), reader["comprobante"] as string, reader["codigo_empleado"] as string, reader["cedula"] as string, reader["departamento"] as string, reader["puesto"] as string, reader["correo"] as string, reader["telefono"] as string, reader["estado_empleado"].ToString() ?? "Activo", reader["fecha_ingreso"] == DBNull.Value ? null : Convert.ToDateTime(reader["fecha_ingreso"]), reader["observaciones"] as string, reader["limite_consumo"] == DBNull.Value ? null : Convert.ToDecimal(reader["limite_consumo"])));
        return items;
    }

    private static void ValidateCliente(ClienteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CodigoEmpleado)) throw new InvalidOperationException("El codigo de empleado/asociado es obligatorio.");
        if (string.IsNullOrWhiteSpace(request.Nombre)) throw new InvalidOperationException("El nombre es obligatorio.");
        if (request.EstadoEmpleado is not ("Activo" or "Inactivo")) throw new InvalidOperationException("El estado debe ser Activo o Inactivo.");
    }

    private static void EnsureCodigoDisponible(SqlConnection connection, string codigo, int? id)
    {
        using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.cliente WHERE codigo_empleado=@codigo AND (@id IS NULL OR idCliente<>@id)", connection);
        command.Parameters.AddWithValue("@codigo", codigo.Trim());
        command.Parameters.AddWithValue("@id", (object?)id ?? DBNull.Value);
        if (Convert.ToInt32(command.ExecuteScalar()) > 0) throw new InvalidOperationException("Ya existe un empleado/asociado con ese codigo.");
    }

    private static void AddClienteParameters(SqlCommand command, ClienteRequest request)
    {
        command.Parameters.AddWithValue("@nombre", request.Nombre.Trim());
        command.Parameters.AddWithValue("@saldo", request.Saldo);
        command.Parameters.AddWithValue("@comprobante", string.IsNullOrWhiteSpace(request.Comprobante) ? request.CodigoEmpleado : request.Comprobante.Trim());
        command.Parameters.AddWithValue("@fecha", DateTime.Today);
        command.Parameters.AddWithValue("@codigo", request.CodigoEmpleado.Trim());
        command.Parameters.AddWithValue("@cedula", (object?)request.Cedula ?? DBNull.Value);
        command.Parameters.AddWithValue("@departamento", (object?)request.Departamento ?? DBNull.Value);
        command.Parameters.AddWithValue("@puesto", (object?)request.Puesto ?? DBNull.Value);
        command.Parameters.AddWithValue("@correo", (object?)request.Correo ?? DBNull.Value);
        command.Parameters.AddWithValue("@telefono", (object?)request.Telefono ?? DBNull.Value);
        command.Parameters.AddWithValue("@estado", request.EstadoEmpleado);
        command.Parameters.AddWithValue("@fechaIngreso", (object?)request.FechaIngreso?.Date ?? DBNull.Value);
        command.Parameters.AddWithValue("@observaciones", (object?)request.Observaciones ?? DBNull.Value);
        command.Parameters.AddWithValue("@limite", (object?)request.LimiteConsumo ?? DBNull.Value);
    }
}
