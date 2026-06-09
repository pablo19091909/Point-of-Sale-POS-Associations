using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/detalle-venta")]
public sealed class DetalleVentaController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public DetalleVentaController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet("por-venta/{factura:long}")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> PorVenta(long factura)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand(@"
SELECT dv.idDetalle, dv.factura, dv.producto_id, i.nombre AS producto, dv.cantidad, dv.precio_unitario,
       dv.cantidad * dv.precio_unitario AS subtotal
FROM dbo.DetalleVenta dv
INNER JOIN dbo.inventario i ON i.idProducto = dv.producto_id
WHERE dv.factura=@factura
ORDER BY i.nombre;", connection);
        command.Parameters.AddWithValue("@factura", factura);
        var rows = new List<object>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new { IdDetalle = reader["idDetalle"], Factura = reader["factura"], IdProducto = reader["producto_id"], Producto = reader["producto"], Cantidad = reader["cantidad"], PrecioUnitario = reader["precio_unitario"], Subtotal = reader["subtotal"] });
        return OkResponse<IReadOnlyList<object>>(rows);
    }
}
