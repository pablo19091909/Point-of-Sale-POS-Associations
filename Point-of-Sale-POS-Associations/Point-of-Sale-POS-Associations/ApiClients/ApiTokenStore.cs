namespace PulperiaPOS.ApiClients;

public static class ApiTokenStore
{
    public static string? AccessToken { get; private set; }

    public static void SetToken(string token) => AccessToken = token;

    public static void Clear() => AccessToken = null;
}
