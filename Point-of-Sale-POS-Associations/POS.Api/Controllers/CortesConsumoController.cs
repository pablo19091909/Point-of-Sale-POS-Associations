using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/cortes-consumo")]
public sealed class CortesConsumoController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public CortesConsumoController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> Get()
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idCorte,fechaInicio,fechaFin,fechaCreacion,estado,totalCorte,observaciones FROM dbo.CorteConsumo ORDER BY idCorte DESC", connection);
        return OkResponse(ReadObjects(command));
    }

    [HttpGet("{id:int}/deduccion")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> Deduccion(int id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand(@"
SELECT COALESCE(NULLIF(c.codigo_empleado,''), c.comprobante, '') AS codigoEmpleado,
       c.nombre, COALESCE(c.departamento,'') AS departamento, COALESCE(c.puesto,'') AS puesto,
       COUNT(*) AS consumos, SUM(CAST(v.total AS DECIMAL(18,2))) AS totalADeducir
FROM dbo.ventas v
LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id
WHERE v.idCorte=@id AND ISNULL(v.estado_corte,N'Pendiente')<>N'Anulado'
GROUP BY c.codigo_empleado,c.comprobante,c.nombre,c.departamento,c.puesto
ORDER BY c.nombre;", connection);
        command.Parameters.AddWithValue("@id", id);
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
