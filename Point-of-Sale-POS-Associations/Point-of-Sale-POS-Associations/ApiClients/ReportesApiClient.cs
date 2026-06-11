using System.Globalization;

namespace PulperiaPOS.ApiClients;

public sealed class ReportesApiClient : ApiClientBase
{
    public ReportesApiClient(ApiOptions? options = null) : base(options) { }

    public Task<ApiEnvelope<DashboardReporteApiDto>?> GetDashboardAsync(DateTime fechaInicio, DateTime fechaFin, string? departamento)
    {
        var query = $"fechaInicio={fechaInicio:yyyy-MM-dd}&fechaFin={fechaFin:yyyy-MM-dd}";
        if (!string.IsNullOrWhiteSpace(departamento))
            query += "&departamento=" + Uri.EscapeDataString(departamento.Trim());

        return GetAsync<ApiEnvelope<DashboardReporteApiDto>>("api/reportes/dashboard?" + query);
    }
}

public sealed record DashboardReporteApiDto(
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
    List<ConsumoPorDiaApiDto> ConsumoPorDia,
    List<TopProductoApiDto> TopProductos,
    List<TopEmpleadoApiDto> TopEmpleados,
    List<ConsumoPorDepartamentoApiDto> ConsumoPorDepartamento,
    List<ProductoStockBajoApiDto> ProductosStockBajoDetalle,
    List<CorteRecienteApiDto> CortesRecientes,
    List<UltimoConsumoApiDto> UltimosConsumos)
{
    public static string Money(decimal value) => value.ToString("C0", CultureInfo.GetCultureInfo("es-CR"));
}

public sealed record ConsumoPorDiaApiDto(DateTime Fecha, decimal Total, int CantidadTransacciones);
public sealed record TopProductoApiDto(string CodigoProducto, string NombreProducto, int CantidadVendida, decimal TotalVendido, int StockActual);
public sealed record TopEmpleadoApiDto(string CodigoEmpleado, string NombreEmpleado, string Departamento, decimal TotalConsumido, int CantidadCompras);
public sealed record ConsumoPorDepartamentoApiDto(string Departamento, decimal TotalConsumido, int CantidadEmpleados);
public sealed record ProductoStockBajoApiDto(string CodigoProducto, string NombreProducto, string Categoria, int StockActual, int StockMinimo, string Estado);
public sealed record CorteRecienteApiDto(int IdCorte, DateTime FechaInicio, DateTime FechaFin, DateTime FechaGeneracion, decimal TotalCorte, int EmpleadosIncluidos, string Estado, bool EnviadoCorreo, DateTime? FechaEnvioCorreo);
public sealed record UltimoConsumoApiDto(DateTime Fecha, string NumeroRecibo, string CodigoEmpleado, string NombreEmpleado, decimal Total, string UsuarioRegistro);
