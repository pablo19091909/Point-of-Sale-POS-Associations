using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using System.Data;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/ventas")]
public sealed class VentasController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public VentasController(SqlConnectionFactory connections) => _connections = connections;

    [HttpPost]
    public ActionResult<ApiResponse<VentaCreadaDto>> Create(VentaRequest request)
    {
        if (request.Items.Count == 0) throw new InvalidOperationException("Agregue al menos un producto.");
        if (string.IsNullOrWhiteSpace(request.MetodoPago)) throw new InvalidOperationException("El metodo de pago es obligatorio.");

        using var connection = _connections.CreateOpenConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
        try
        {
            if (request.ClienteId.HasValue)
                ValidateCliente(connection, transaction, request.ClienteId.Value, request.MetodoPago);

            var lineas = new List<(string IdProducto, string Nombre, int Cantidad, decimal Precio, decimal Subtotal)>();
            foreach (var item in request.Items)
            {
                if (item.Cantidad <= 0) throw new InvalidOperationException("La cantidad debe ser mayor que cero.");
                using var product = new SqlCommand("SELECT nombre, precio, stock FROM dbo.inventario WITH (UPDLOCK) WHERE idProducto=@id", connection, transaction);
                product.Parameters.AddWithValue("@id", item.IdProducto);
                using var reader = product.ExecuteReader();
                if (!reader.Read()) throw new InvalidOperationException($"Producto no encontrado: {item.IdProducto}");
                var nombre = reader["nombre"].ToString() ?? "";
                var precio = Convert.ToDecimal(reader["precio"]);
                var stock = Convert.ToInt32(reader["stock"]);
                reader.Close();
                if (stock < item.Cantidad) throw new InvalidOperationException($"Stock insuficiente para {nombre}. Disponible: {stock}");
                lineas.Add((item.IdProducto, nombre, item.Cantidad, precio, precio * item.Cantidad));
            }

            var total = lineas.Sum(x => x.Subtotal);
            if (request.MetodoPago.Equals("Saldo Cliente", StringComparison.OrdinalIgnoreCase))
                ValidateSaldo(connection, transaction, request.ClienteId, total);
            if (request.MetodoPago.Contains("SINPE", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(request.NumeroComprobante))
                throw new InvalidOperationException("Debe indicar numero de comprobante para SINPE.");
            if (request.MetodoPago.Contains("Datafono", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(request.NumeroVoucher))
                throw new InvalidOperationException("Debe indicar numero de voucher para datafono.");

            using var sale = new SqlCommand(@"
INSERT INTO dbo.ventas (cliente_id,total,fecha,hora,usuario_id,metodo_pago,numero_voucher,numero_comprobante,monto_pagado,vuelto)
OUTPUT INSERTED.factura
VALUES (@cliente,@total,@fecha,@hora,@usuario,@metodo,@voucher,@comprobante,@pagado,@vuelto);", connection, transaction);
            sale.Parameters.AddWithValue("@cliente", (object?)request.ClienteId ?? DBNull.Value);
            sale.Parameters.AddWithValue("@total", Convert.ToDouble(total));
            sale.Parameters.AddWithValue("@fecha", DateTime.Today);
            sale.Parameters.AddWithValue("@hora", DateTime.Now.TimeOfDay);
            sale.Parameters.AddWithValue("@usuario", CurrentUserId == 0 ? DBNull.Value : CurrentUserId);
            sale.Parameters.AddWithValue("@metodo", request.MetodoPago.Trim());
            sale.Parameters.AddWithValue("@voucher", (object?)request.NumeroVoucher ?? DBNull.Value);
            sale.Parameters.AddWithValue("@comprobante", (object?)request.NumeroComprobante ?? DBNull.Value);
            sale.Parameters.AddWithValue("@pagado", request.MontoPagado);
            sale.Parameters.AddWithValue("@vuelto", Math.Max(0, request.MontoPagado - Convert.ToDouble(total)));
            var factura = Convert.ToInt64(sale.ExecuteScalar());

            foreach (var item in lineas)
            {
                using var detail = new SqlCommand("INSERT INTO dbo.DetalleVenta (factura,producto_id,cantidad,precio_unitario) VALUES (@f,@p,@c,@pu)", connection, transaction);
                detail.Parameters.AddWithValue("@f", factura);
                detail.Parameters.AddWithValue("@p", item.IdProducto);
                detail.Parameters.AddWithValue("@c", item.Cantidad);
                detail.Parameters.AddWithValue("@pu", Convert.ToDouble(item.Precio));
                detail.ExecuteNonQuery();

                using var stock = new SqlCommand("UPDATE dbo.inventario SET stock=stock-@c, vendido=vendido+@c WHERE idProducto=@p", connection, transaction);
                stock.Parameters.AddWithValue("@c", item.Cantidad);
                stock.Parameters.AddWithValue("@p", item.IdProducto);
                stock.ExecuteNonQuery();
            }

            if (request.MetodoPago.Equals("Saldo Cliente", StringComparison.OrdinalIgnoreCase) && request.ClienteId.HasValue)
            {
                using var saldo = new SqlCommand("UPDATE dbo.cliente SET saldo=saldo-@total WHERE idCliente=@id", connection, transaction);
                saldo.Parameters.AddWithValue("@total", Convert.ToDouble(total));
                saldo.Parameters.AddWithValue("@id", request.ClienteId.Value);
                saldo.ExecuteNonQuery();
            }

            transaction.Commit();
            return OkResponse(new VentaCreadaDto(factura, total), "Venta registrada.");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    [HttpGet("{id:long}")]
    public ActionResult<ApiResponse<VentaDto>> GetById(long id)
    {
        using var connection = _connections.CreateOpenConnection();
        var venta = ReadVenta(connection, id);
        return venta is null ? NotFound(ApiResponse<VentaDto>.Fail("Venta no encontrada.")) : OkResponse(venta);
    }

    [HttpGet("por-fecha")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> PorFecha([FromQuery] DateTime desde, [FromQuery] DateTime hasta) =>
        OkResponse<IReadOnlyList<object>>(QueryVentas("v.fecha >= @desde AND v.fecha <= @hasta", cmd => { cmd.Parameters.AddWithValue("@desde", desde.Date); cmd.Parameters.AddWithValue("@hasta", hasta.Date); }));

    [HttpGet("por-cliente/{clienteId:int}")]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> PorCliente(int clienteId) =>
        OkResponse<IReadOnlyList<object>>(QueryVentas("v.cliente_id = @cliente", cmd => cmd.Parameters.AddWithValue("@cliente", clienteId)));

    [HttpPost("{id:long}/anular")]
    public ActionResult<ApiResponse> Anular(long id)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("UPDATE dbo.ventas SET estado_corte=N'Anulado' WHERE factura=@id AND estado_corte<>N'Cerrado'", connection);
        command.Parameters.AddWithValue("@id", id);
        return command.ExecuteNonQuery() == 0 ? BadRequest(ApiResponse.Fail("No se pudo anular la venta; puede no existir o estar cerrada.")) : OkResponse("Venta anulada.");
    }

    private static void ValidateCliente(SqlConnection connection, SqlTransaction transaction, int clienteId, string metodo)
    {
        using var command = new SqlCommand("SELECT estado_empleado FROM dbo.cliente WHERE idCliente=@id", connection, transaction);
        command.Parameters.AddWithValue("@id", clienteId);
        var estado = command.ExecuteScalar()?.ToString();
        if (estado is null) throw new InvalidOperationException("Empleado/asociado no encontrado.");
        if (metodo.Equals("Consumo Interno", StringComparison.OrdinalIgnoreCase) && estado != "Activo")
            throw new InvalidOperationException("Solo se pueden registrar consumos a empleados/asociados activos.");
    }

    private static void ValidateSaldo(SqlConnection connection, SqlTransaction transaction, int? clienteId, decimal total)
    {
        if (!clienteId.HasValue) throw new InvalidOperationException("Debe seleccionar cliente para pago con saldo.");
        using var command = new SqlCommand("SELECT saldo FROM dbo.cliente WHERE idCliente=@id", connection, transaction);
        command.Parameters.AddWithValue("@id", clienteId.Value);
        var saldo = Convert.ToDecimal(command.ExecuteScalar() ?? 0);
        if (saldo < total) throw new InvalidOperationException("Saldo de cliente insuficiente.");
    }

    private List<object> QueryVentas(string where, Action<SqlCommand> configure)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand($"SELECT v.factura, c.nombre AS cliente, v.total, v.fecha, v.hora, v.metodo_pago, v.estado_corte FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id WHERE {where} ORDER BY v.fecha DESC, v.hora DESC", connection);
        configure(command);
        var rows = new List<object>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new { Factura = reader["factura"], Cliente = reader["cliente"], Total = reader["total"], Fecha = reader["fecha"], Hora = reader["hora"], MetodoPago = reader["metodo_pago"], EstadoCorte = reader["estado_corte"] });
        return rows;
    }

    private static VentaDto? ReadVenta(SqlConnection connection, long id)
    {
        using var head = new SqlCommand("SELECT v.factura,v.cliente_id,c.nombre AS cliente,v.total,v.fecha,v.hora,v.metodo_pago FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id WHERE v.factura=@id", connection);
        head.Parameters.AddWithValue("@id", id);
        using var reader = head.ExecuteReader();
        if (!reader.Read()) return null;
        var dto = new VentaDto(Convert.ToInt64(reader["factura"]), reader["cliente_id"] == DBNull.Value ? null : Convert.ToInt32(reader["cliente_id"]), reader["cliente"] as string, Convert.ToDecimal(reader["total"]), Convert.ToDateTime(reader["fecha"]), (TimeSpan)reader["hora"], reader["metodo_pago"] as string, Array.Empty<VentaItemDto>());
        reader.Close();
        using var detail = new SqlCommand("SELECT dv.producto_id,i.nombre,dv.cantidad,dv.precio_unitario FROM dbo.DetalleVenta dv INNER JOIN dbo.inventario i ON i.idProducto=dv.producto_id WHERE dv.factura=@id", connection);
        detail.Parameters.AddWithValue("@id", id);
        var items = new List<VentaItemDto>();
        using var d = detail.ExecuteReader();
        while (d.Read())
        {
            var precio = Convert.ToDecimal(d["precio_unitario"]);
            var cantidad = Convert.ToInt32(d["cantidad"]);
            items.Add(new VentaItemDto(d["producto_id"].ToString() ?? "", d["nombre"].ToString() ?? "", cantidad, precio, precio * cantidad));
        }
        return dto with { Items = items };
    }
}
