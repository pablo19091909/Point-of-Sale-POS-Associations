using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/reportes")]
public sealed class ReportesController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    private const int StockMinimoDefault = 5;

    public ReportesController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet("dashboard")]
    [Authorize(Roles = "Administrador")]
    public ActionResult<ApiResponse<DashboardReporteDto>> Dashboard(
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin,
        [FromQuery] string? departamento = null,
        [FromQuery] int? empleadoId = null)
    {
        var fin = (fechaFin ?? DateTime.Today).Date;
        var inicio = (fechaInicio ?? fin.AddDays(-29)).Date;
        if (inicio > fin)
            throw new InvalidOperationException("Seleccione un rango de fechas valido.");

        using var connection = _connections.CreateOpenConnection();
        var parameters = new DashboardParameters(inicio, fin, departamento, empleadoId);

        var consumoDia = ScalarDecimal(connection, BuildVentasFilterSql(
            "SELECT COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.fecha = CAST(GETDATE() AS DATE)", parameters, includeRange: false), parameters, includeRange: false);
        var transaccionesDia = ScalarInt(connection, BuildVentasFilterSql(
            "SELECT COUNT(*) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.fecha = CAST(GETDATE() AS DATE)", parameters, includeRange: false), parameters, includeRange: false);

        var mesInicio = new DateTime(fin.Year, fin.Month, 1);
        var mesFin = mesInicio.AddMonths(1).AddDays(-1);
        var mesAnteriorInicio = mesInicio.AddMonths(-1);
        var mesAnteriorFin = mesInicio.AddDays(-1);
        var consumoMes = ScalarDecimal(connection, BuildVentasFilterSql(
            "SELECT COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.fecha BETWEEN @MesInicio AND @MesFin", parameters, includeRange: false),
            parameters, includeRange: false, extra: cmd =>
            {
                cmd.Parameters.AddWithValue("@MesInicio", mesInicio);
                cmd.Parameters.AddWithValue("@MesFin", mesFin);
            });
        var consumoMesAnterior = ScalarDecimal(connection, BuildVentasFilterSql(
            "SELECT COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.fecha BETWEEN @MesAnteriorInicio AND @MesAnteriorFin", parameters, includeRange: false),
            parameters, includeRange: false, extra: cmd =>
            {
                cmd.Parameters.AddWithValue("@MesAnteriorInicio", mesAnteriorInicio);
                cmd.Parameters.AddWithValue("@MesAnteriorFin", mesAnteriorFin);
            });

        var consumoPeriodo = ScalarDecimal(connection, BuildVentasFilterSql(
            "SELECT COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            null, parameters), parameters);
        var transaccionesPeriodo = ScalarInt(connection, BuildVentasFilterSql(
            "SELECT COUNT(*) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            null, parameters), parameters);
        var empleadosConConsumo = ScalarInt(connection, BuildVentasFilterSql(
            "SELECT COUNT(DISTINCT v.cliente_id) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.cliente_id IS NOT NULL", parameters), parameters);
        var productosVendidos = ScalarInt(connection, BuildVentasFilterSql(
            "SELECT COALESCE(SUM(dv.cantidad),0) FROM dbo.ventas v INNER JOIN dbo.DetalleVenta dv ON dv.factura=v.factura LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            null, parameters), parameters);
        var productosStockBajo = ScalarInt(connection,
            "SELECT COUNT(*) FROM dbo.inventario WHERE stock <= @StockMinimo",
            parameters, includeRange: false, extra: cmd => cmd.Parameters.AddWithValue("@StockMinimo", StockMinimoDefault));
        var totalPendientePlanilla = ScalarDecimal(connection, BuildVentasFilterSql(
            "SELECT COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "(v.estado_corte IS NULL OR v.estado_corte = N'Pendiente')", parameters), parameters);
        var empleadosPendientesPlanilla = ScalarInt(connection, BuildVentasFilterSql(
            "SELECT COUNT(DISTINCT v.cliente_id) FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "(v.estado_corte IS NULL OR v.estado_corte = N'Pendiente') AND v.cliente_id IS NOT NULL", parameters), parameters);

        var ultimoCorte = ReadUltimoCorte(connection);
        var dto = new DashboardReporteDto(
            inicio,
            fin,
            consumoDia,
            transaccionesDia,
            consumoMes,
            consumoMesAnterior,
            consumoPeriodo,
            transaccionesPeriodo,
            transaccionesPeriodo == 0 ? 0 : consumoPeriodo / transaccionesPeriodo,
            empleadosConConsumo,
            productosVendidos,
            productosStockBajo,
            ultimoCorte.Total,
            ultimoCorte.Periodo,
            ultimoCorte.Estado,
            totalPendientePlanilla,
            empleadosPendientesPlanilla,
            DateTime.Now,
            ReadConsumoPorDia(connection, parameters),
            ReadTopProductos(connection, parameters),
            ReadTopEmpleados(connection, parameters),
            ReadConsumoPorDepartamento(connection, parameters),
            ReadProductosStockBajo(connection),
            ReadCortesRecientes(connection),
            ReadUltimosConsumos(connection, parameters));

        return OkResponse(dto, "Dashboard cargado.");
    }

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

    private sealed record DashboardParameters(DateTime FechaInicio, DateTime FechaFin, string? Departamento, int? EmpleadoId);

    private static string BuildVentasFilterSql(string selectFrom, string? extraWhere, DashboardParameters p, bool includeRange = true)
    {
        var filtros = new List<string>();
        if (includeRange)
            filtros.Add("v.fecha >= @FechaInicio AND v.fecha <= @FechaFin");
        filtros.Add("(v.estado_corte IS NULL OR v.estado_corte <> N'Anulado')");
        if (!string.IsNullOrWhiteSpace(p.Departamento))
            filtros.Add("c.departamento = @Departamento");
        if (p.EmpleadoId.HasValue)
            filtros.Add("v.cliente_id = @EmpleadoId");
        if (!string.IsNullOrWhiteSpace(extraWhere))
            filtros.Add(extraWhere);
        return $"{selectFrom} WHERE {string.Join(" AND ", filtros)}";
    }

    private static SqlCommand CreateCommand(SqlConnection connection, string sql, DashboardParameters p, bool includeRange = true, Action<SqlCommand>? extra = null)
    {
        var command = new SqlCommand(sql, connection);
        if (includeRange)
        {
            command.Parameters.AddWithValue("@FechaInicio", p.FechaInicio);
            command.Parameters.AddWithValue("@FechaFin", p.FechaFin);
        }
        if (!string.IsNullOrWhiteSpace(p.Departamento))
            command.Parameters.AddWithValue("@Departamento", p.Departamento.Trim());
        if (p.EmpleadoId.HasValue)
            command.Parameters.AddWithValue("@EmpleadoId", p.EmpleadoId.Value);
        extra?.Invoke(command);
        return command;
    }

    private static decimal ScalarDecimal(SqlConnection connection, string sql, DashboardParameters p, bool includeRange = true, Action<SqlCommand>? extra = null)
    {
        using var command = CreateCommand(connection, sql, p, includeRange, extra);
        return Convert.ToDecimal(command.ExecuteScalar() ?? 0);
    }

    private static int ScalarInt(SqlConnection connection, string sql, DashboardParameters p, bool includeRange = true, Action<SqlCommand>? extra = null)
    {
        using var command = CreateCommand(connection, sql, p, includeRange, extra);
        return Convert.ToInt32(command.ExecuteScalar() ?? 0);
    }

    private static IReadOnlyList<ConsumoPorDiaDto> ReadConsumoPorDia(SqlConnection connection, DashboardParameters p)
    {
        var sql = BuildVentasFilterSql(@"
SELECT v.fecha, COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) AS total, COUNT(*) AS cantidad
FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            null, p) + " GROUP BY v.fecha ORDER BY v.fecha";
        using var command = CreateCommand(connection, sql, p);
        using var reader = command.ExecuteReader();
        var data = new List<ConsumoPorDiaDto>();
        while (reader.Read())
            data.Add(new ConsumoPorDiaDto(Convert.ToDateTime(reader["fecha"]), Convert.ToDecimal(reader["total"]), Convert.ToInt32(reader["cantidad"])));
        return data;
    }

    private static IReadOnlyList<TopProductoDto> ReadTopProductos(SqlConnection connection, DashboardParameters p)
    {
        var sql = BuildVentasFilterSql(@"
SELECT TOP 10 i.idProducto, i.nombre, SUM(dv.cantidad) AS cantidad, SUM(CAST(dv.cantidad * dv.precio_unitario AS DECIMAL(18,2))) AS total, MAX(i.stock) AS stock
FROM dbo.ventas v
INNER JOIN dbo.DetalleVenta dv ON dv.factura=v.factura
INNER JOIN dbo.inventario i ON i.idProducto=dv.producto_id
LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            null, p) + " GROUP BY i.idProducto, i.nombre ORDER BY cantidad DESC, total DESC";
        using var command = CreateCommand(connection, sql, p);
        using var reader = command.ExecuteReader();
        var data = new List<TopProductoDto>();
        while (reader.Read())
            data.Add(new TopProductoDto(reader["idProducto"].ToString() ?? "", reader["nombre"].ToString() ?? "", Convert.ToInt32(reader["cantidad"]), Convert.ToDecimal(reader["total"]), Convert.ToInt32(reader["stock"])));
        return data;
    }

    private static IReadOnlyList<TopEmpleadoDto> ReadTopEmpleados(SqlConnection connection, DashboardParameters p)
    {
        var sql = BuildVentasFilterSql(@"
SELECT TOP 10 COALESCE(c.codigo_empleado,c.comprobante,N'') AS codigo, c.nombre, COALESCE(c.departamento,N'Sin departamento') AS departamento,
       COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) AS total, COUNT(*) AS compras
FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.cliente_id IS NOT NULL", p) + " GROUP BY c.codigo_empleado, c.comprobante, c.nombre, c.departamento ORDER BY total DESC";
        using var command = CreateCommand(connection, sql, p);
        using var reader = command.ExecuteReader();
        var data = new List<TopEmpleadoDto>();
        while (reader.Read())
            data.Add(new TopEmpleadoDto(reader["codigo"].ToString() ?? "", reader["nombre"].ToString() ?? "", reader["departamento"].ToString() ?? "Sin departamento", Convert.ToDecimal(reader["total"]), Convert.ToInt32(reader["compras"])));
        return data;
    }

    private static IReadOnlyList<ConsumoPorDepartamentoDto> ReadConsumoPorDepartamento(SqlConnection connection, DashboardParameters p)
    {
        var sql = BuildVentasFilterSql(@"
SELECT COALESCE(NULLIF(c.departamento,N''),N'Sin departamento') AS departamento,
       COALESCE(SUM(CAST(v.total AS DECIMAL(18,2))),0) AS total,
       COUNT(DISTINCT v.cliente_id) AS empleados
FROM dbo.ventas v LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id",
            "v.cliente_id IS NOT NULL", p) + " GROUP BY COALESCE(NULLIF(c.departamento,N''),N'Sin departamento') ORDER BY total DESC";
        using var command = CreateCommand(connection, sql, p);
        using var reader = command.ExecuteReader();
        var data = new List<ConsumoPorDepartamentoDto>();
        while (reader.Read())
            data.Add(new ConsumoPorDepartamentoDto(reader["departamento"].ToString() ?? "Sin departamento", Convert.ToDecimal(reader["total"]), Convert.ToInt32(reader["empleados"])));
        return data;
    }

    private static IReadOnlyList<ProductoStockBajoDto> ReadProductosStockBajo(SqlConnection connection)
    {
        using var command = new SqlCommand(@"
SELECT TOP 20 idProducto, nombre, stock
FROM dbo.inventario
WHERE stock <= @StockMinimo
ORDER BY stock ASC, nombre", connection);
        command.Parameters.AddWithValue("@StockMinimo", StockMinimoDefault);
        using var reader = command.ExecuteReader();
        var data = new List<ProductoStockBajoDto>();
        while (reader.Read())
        {
            var stock = Convert.ToInt32(reader["stock"]);
            var estado = stock <= 0 ? "Critico" : "Bajo";
            data.Add(new ProductoStockBajoDto(reader["idProducto"].ToString() ?? "", reader["nombre"].ToString() ?? "", "Sin categoria", stock, StockMinimoDefault, estado));
        }
        return data;
    }

    private static IReadOnlyList<CorteRecienteDto> ReadCortesRecientes(SqlConnection connection)
    {
        using var command = new SqlCommand(@"
SELECT TOP 8 cc.idCorte, cc.fechaInicio, cc.fechaFin, cc.fechaCreacion, cc.totalCorte, cc.estado,
       COUNT(DISTINCT v.cliente_id) AS empleados
FROM dbo.CorteConsumo cc
LEFT JOIN dbo.ventas v ON v.idCorte=cc.idCorte
GROUP BY cc.idCorte, cc.fechaInicio, cc.fechaFin, cc.fechaCreacion, cc.totalCorte, cc.estado
ORDER BY cc.fechaCreacion DESC", connection);
        using var reader = command.ExecuteReader();
        var data = new List<CorteRecienteDto>();
        while (reader.Read())
            data.Add(new CorteRecienteDto(Convert.ToInt32(reader["idCorte"]), Convert.ToDateTime(reader["fechaInicio"]), Convert.ToDateTime(reader["fechaFin"]), Convert.ToDateTime(reader["fechaCreacion"]), Convert.ToDecimal(reader["totalCorte"]), Convert.ToInt32(reader["empleados"]), reader["estado"].ToString() ?? "", false, null));
        return data;
    }

    private static IReadOnlyList<UltimoConsumoDto> ReadUltimosConsumos(SqlConnection connection, DashboardParameters p)
    {
        var sql = BuildVentasFilterSql(@"
SELECT TOP 12 v.fecha, v.factura, COALESCE(c.codigo_empleado,c.comprobante,N'') AS codigo, c.nombre AS empleado,
       CAST(v.total AS DECIMAL(18,2)) AS total, COALESCE(u.nombre,N'') AS usuario
FROM dbo.ventas v
LEFT JOIN dbo.cliente c ON c.idCliente=v.cliente_id
LEFT JOIN dbo.usuario u ON u.idUsuario=v.usuario_id",
            null, p) + " ORDER BY v.fecha DESC, v.hora DESC, v.factura DESC";
        using var command = CreateCommand(connection, sql, p);
        using var reader = command.ExecuteReader();
        var data = new List<UltimoConsumoDto>();
        while (reader.Read())
            data.Add(new UltimoConsumoDto(Convert.ToDateTime(reader["fecha"]), reader["factura"].ToString() ?? "", reader["codigo"].ToString() ?? "", reader["empleado"].ToString() ?? "", Convert.ToDecimal(reader["total"]), reader["usuario"].ToString() ?? ""));
        return data;
    }

    private static (decimal Total, string Periodo, string Estado) ReadUltimoCorte(SqlConnection connection)
    {
        using var command = new SqlCommand(@"
SELECT TOP 1 totalCorte, fechaInicio, fechaFin, estado
FROM dbo.CorteConsumo
ORDER BY fechaCreacion DESC", connection);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return (0, "Sin cortes", "Pendiente");
        var inicio = Convert.ToDateTime(reader["fechaInicio"]).ToString("dd/MM/yyyy");
        var fin = Convert.ToDateTime(reader["fechaFin"]).ToString("dd/MM/yyyy");
        return (Convert.ToDecimal(reader["totalCorte"]), $"{inicio} - {fin}", reader["estado"].ToString() ?? "");
    }
}
