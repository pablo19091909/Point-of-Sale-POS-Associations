namespace PulperiaPOS.ApiClients;

public sealed class ApiOptions
{
    public string BaseUrl { get; set; } =
        Environment.GetEnvironmentVariable("POS_API_BASE_URL") ?? "http://127.0.0.1:5091";
}
