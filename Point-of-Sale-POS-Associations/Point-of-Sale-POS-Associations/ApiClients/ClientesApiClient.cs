namespace PulperiaPOS.ApiClients;

public sealed class ClientesApiClient : ApiClientBase
{
    public ClientesApiClient(ApiOptions? options = null) : base(options) { }

    public Task<ApiEnvelope<List<ClienteApiDto>>?> GetActivosAsync() =>
        GetAsync<ApiEnvelope<List<ClienteApiDto>>>("api/clientes?soloActivos=true");
}

public sealed record ClienteApiDto(int IdCliente, string Nombre, string? CodigoEmpleado, string? Departamento, string EstadoEmpleado);
