namespace PulperiaPOS.ApiClients;

public sealed class AuthApiClient : ApiClientBase
{
    public AuthApiClient(ApiOptions? options = null) : base(options) { }

    public async Task<ApiEnvelope<LoginApiResponse>?> LoginAsync(string usuario, string contrasena)
    {
        var result = await PostAsync<ApiEnvelope<LoginApiResponse>>("api/auth/login", new LoginApiRequest(usuario, contrasena));
        if (result?.Success == true && !string.IsNullOrWhiteSpace(result.Data?.Token))
        {
            ApiTokenStore.SetToken(result.Data.Token);
            ApiSession.Set(result.Data);
        }
        else
        {
            ApiTokenStore.Clear();
            ApiSession.Clear();
        }

        return result;
    }
}

public sealed record LoginApiRequest(string Usuario, string Contrasena);
public sealed record LoginApiResponse(int IdUsuario, string Nombre, string Rol, string Token);
