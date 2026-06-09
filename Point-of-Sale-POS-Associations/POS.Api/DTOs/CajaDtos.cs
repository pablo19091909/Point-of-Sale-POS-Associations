namespace POS.Api.DTOs;

public sealed record MovimientoCajaRequest(double Monto, string? Motivo);
public sealed record CierreCajaRequest(decimal TotalEfectivo, decimal TotalSinpe, decimal TotalDatafono, string? Observaciones);
public sealed record CierreCajaDto(int IdCierre, DateTime Fecha, TimeSpan Hora, decimal TotalEfectivo, decimal TotalSinpe, decimal TotalDatafono, string? Observaciones);
