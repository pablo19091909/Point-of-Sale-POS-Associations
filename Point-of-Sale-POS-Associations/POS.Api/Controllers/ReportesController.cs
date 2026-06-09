using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/reportes")]
public sealed class ReportesController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public ReportesController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet("ventas-mensuales")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> VentasMensuales() =>
        Query("SELECT YEAR(fecha) AS anio, MONTH(fecha) AS mes, COUNT(*) AS cantidad, SUM(total) AS total FROM dbo.ventas GROUP BY YEAR(fecha), MONTH(fecha) ORDER BY anio DESC, mes DESC");

    [HttpGet("productos-mas-vendidos")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> ProductosMasVendidos() =>
        Query("SELECT TOP 20 i.idProducto, i.nombre, SUM(dv.cantidad) AS cantidad, SUM(dv.cantidad * dv.precio_unitario) AS total FROM dbo.DetalleVenta dv INNER JOIN dbo.inventario i ON i.idProducto=dv.producto_id GROUP BY i.idProducto,i.nombre ORDER BY cantidad DESC");

    [HttpGet("metodos-pago")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> MetodosPago() =>
        Query("SELECT COALESCE(metodo_pago,N'Sin metodo') AS metodo, COUNT(*) AS cantidad, SUM(total) AS total FROM dbo.ventas GROUP BY metodo_pago ORDER BY total DESC");

    [HttpGet("inventario-bajo")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> InventarioBajo([FromQuery] int limite = 5)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idProducto,nombre,stock FROM dbo.inventario WHERE stock<=@limite ORDER BY stock", connection);
        command.Parameters.AddWithValue("@limite", limite);
        return OkResponse(ReadObjects(command));
    }

    private ActionResult<ApiResponse<IReadOnlyList<object>>> Query(string sql)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand(sql, connection);
        return OkResponse(ReadObjects(command));
    }

    private static IReadOnlyList<object> ReadObjects(SqlCommand command)
    {
        var rows = new List<object>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var row = new Dictionary<string, object?>();
            for (var i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }
}
