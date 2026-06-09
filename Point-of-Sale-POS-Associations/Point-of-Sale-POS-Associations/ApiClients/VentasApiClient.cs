namespace PulperiaPOS.ApiClients;

public sealed class VentasApiClient : ApiClientBase
{
    public VentasApiClient(ApiOptions? options = null) : base(options) { }

    public Task<ApiEnvelope<VentaCreadaApiDto>?> CrearAsync(VentaApiRequest venta) =>
        PostAsync<ApiEnvelope<VentaCreadaApiDto>>("api/ventas", venta);
}

public sealed record VentaApiRequest(
    int? ClienteId,
    string MetodoPago,
    string? NumeroVoucher,
    string? NumeroComprobante,
    double MontoPagado,
    IReadOnlyList<VentaItemApiRequest> Items);

public sealed record VentaItemApiRequest(string IdProducto, int Cantidad);
public sealed record VentaCreadaApiDto(long Factura, decimal Total);
