using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace PulperiaPOS.ApiClients;

public abstract class ApiClientBase
{
    protected readonly HttpClient Http;

    protected ApiClientBase(ApiOptions? options = null)
    {
        options ??= new ApiOptions();
        Http = new HttpClient { BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/") };
    }

    protected void ApplyToken()
    {
        Http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(ApiTokenStore.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", ApiTokenStore.AccessToken);
    }

    protected async Task<T?> GetAsync<T>(string path)
    {
        ApplyToken();
        var response = await Http.GetAsync(path);
        return await ReadResponseAsync<T>(response);
    }

    protected async Task<T?> PostAsync<T>(string path, object body)
    {
        ApplyToken();
        var response = await Http.PostAsJsonAsync(path, body);
        return await ReadResponseAsync<T>(response);
    }

    private static async Task<T?> ReadResponseAsync<T>(HttpResponseMessage response)
    {
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            throw new ApiAuthenticationException("La sesión no está autorizada. Inicie sesión nuevamente.");

        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            throw new ApiAuthenticationException("El usuario no tiene permisos para ejecutar esta operación.");

        T? result = default;
        try
        {
            result = await response.Content.ReadFromJsonAsync<T>();
        }
        catch
        {
            if (response.IsSuccessStatusCode)
                throw;
        }

        if (!response.IsSuccessStatusCode && result == null)
            throw new HttpRequestException(
                $"POS.Api devolvió HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);

        return result;
    }
}

public sealed class ApiAuthenticationException : Exception
{
    public ApiAuthenticationException(string message) : base(message) { }
}
