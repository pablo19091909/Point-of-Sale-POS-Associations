namespace POS.Api.DTOs;

public sealed record DashboardReporteDto(
    DateTime FechaInicio,
    DateTime FechaFin,
    decimal ConsumoDia,
    int TransaccionesDia,
    decimal ConsumoMes,
    decimal ConsumoMesAnterior,
    decimal ConsumoPeriodo,
    int TransaccionesPeriodo,
    decimal PromedioTransaccion,
    int EmpleadosConConsumo,
    int ProductosVendidos,
    int ProductosStockBajo,
    decimal TotalUltimoCorte,
    string PeriodoUltimoCorte,
    string EstadoUltimoCorte,
    decimal TotalPendientePlanilla,
    int EmpleadosPendientesPlanilla,
    DateTime FechaActualizacion,
    IReadOnlyList<ConsumoPorDiaDto> ConsumoPorDia,
    IReadOnlyList<TopProductoDto> TopProductos,
    IReadOnlyList<TopEmpleadoDto> TopEmpleados,
    IReadOnlyList<ConsumoPorDepartamentoDto> ConsumoPorDepartamento,
    IReadOnlyList<ProductoStockBajoDto> ProductosStockBajoDetalle,
    IReadOnlyList<CorteRecienteDto> CortesRecientes,
    IReadOnlyList<UltimoConsumoDto> UltimosConsumos);

public sealed record ConsumoPorDiaDto(DateTime Fecha, decimal Total, int CantidadTransacciones);

public sealed record TopProductoDto(
    string CodigoProducto,
    string NombreProducto,
    int CantidadVendida,
    decimal TotalVendido,
    int StockActual);

public sealed record TopEmpleadoDto(
    string CodigoEmpleado,
    string NombreEmpleado,
    string Departamento,
    decimal TotalConsumido,
    int CantidadCompras);

public sealed record ConsumoPorDepartamentoDto(
    string Departamento,
    decimal TotalConsumido,
    int CantidadEmpleados);

public sealed record ProductoStockBajoDto(
    string CodigoProducto,
    string NombreProducto,
    string Categoria,
    int StockActual,
    int StockMinimo,
    string Estado);

public sealed record CorteRecienteDto(
    int IdCorte,
    DateTime FechaInicio,
    DateTime FechaFin,
    DateTime FechaGeneracion,
    decimal TotalCorte,
    int EmpleadosIncluidos,
    string Estado,
    bool EnviadoCorreo,
    DateTime? FechaEnvioCorreo);

public sealed record UltimoConsumoDto(
    DateTime Fecha,
    string NumeroRecibo,
    string CodigoEmpleado,
    string NombreEmpleado,
    decimal Total,
    string UsuarioRegistro);
