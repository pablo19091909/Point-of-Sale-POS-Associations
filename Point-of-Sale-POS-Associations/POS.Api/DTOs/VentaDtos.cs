namespace POS.Api.DTOs;

public sealed record VentaItemRequest(string IdProducto, int Cantidad);

public sealed record VentaRequest(
    int? ClienteId,
    string MetodoPago,
    string? NumeroVoucher,
    string? NumeroComprobante,
    double MontoPagado,
    IReadOnlyList<VentaItemRequest> Items);

public sealed record VentaItemDto(string IdProducto, string Producto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);
public sealed record VentaDto(long Factura, int? ClienteId, string? Cliente, decimal Total, DateTime Fecha, TimeSpan Hora, string? MetodoPago, IReadOnlyList<VentaItemDto> Items);
public sealed record VentaCreadaDto(long Factura, decimal Total);
