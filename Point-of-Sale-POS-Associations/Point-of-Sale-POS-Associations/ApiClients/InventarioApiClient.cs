namespace PulperiaPOS.ApiClients;

public sealed class InventarioApiClient : ApiClientBase
{
    public InventarioApiClient(ApiOptions? options = null) : base(options) { }

    public Task<ApiEnvelope<List<ProductoApiDto>>?> BuscarAsync(string busqueda) =>
        GetAsync<ApiEnvelope<List<ProductoApiDto>>>($"api/inventario?busqueda={Uri.EscapeDataString(busqueda)}");
}

public sealed record ProductoApiDto(string IdProducto, string Nombre, decimal Precio, int Stock);
