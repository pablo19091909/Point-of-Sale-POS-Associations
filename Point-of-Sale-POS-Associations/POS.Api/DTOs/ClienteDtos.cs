namespace POS.Api.DTOs;

public sealed record ClienteDto(
    int IdCliente,
    string Nombre,
    double Saldo,
    string? Comprobante,
    string? CodigoEmpleado,
    string? Cedula,
    string? Departamento,
    string? Puesto,
    string? Correo,
    string? Telefono,
    string EstadoEmpleado,
    DateTime? FechaIngreso,
    string? Observaciones,
    decimal? LimiteConsumo);

public sealed record ClienteRequest(
    string Nombre,
    double Saldo,
    string? Comprobante,
    string CodigoEmpleado,
    string? Cedula,
    string? Departamento,
    string? Puesto,
    string? Correo,
    string? Telefono,
    string EstadoEmpleado,
    DateTime? FechaIngreso,
    string? Observaciones,
    decimal? LimiteConsumo);

public sealed record CargarSaldoRequest(double Monto, string? Motivo);
