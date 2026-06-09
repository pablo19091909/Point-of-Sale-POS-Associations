namespace POS.Api.Security;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "POS.Api";
    public string Audience { get; set; } = "PulperiaPOS.WPF";
    public string SigningKey { get; set; } = "CAMBIAR_EN_AZURE_APP_SETTINGS_CLAVE_MINIMA_32_CARACTERES";
    public int ExpirationMinutes { get; set; } = 480;
}
