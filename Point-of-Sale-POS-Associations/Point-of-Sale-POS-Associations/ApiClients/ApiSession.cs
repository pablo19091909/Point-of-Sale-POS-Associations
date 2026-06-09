namespace PulperiaPOS.ApiClients;

public static class ApiSession
{
    public static int IdUsuario { get; private set; }
    public static string NombreUsuario { get; private set; } = string.Empty;
    public static string RolUsuario { get; private set; } = string.Empty;
    public static bool IsAuthenticated => !string.IsNullOrWhiteSpace(ApiTokenStore.AccessToken);

    public static void Set(LoginApiResponse login)
    {
        IdUsuario = login.IdUsuario;
        NombreUsuario = login.Nombre;
        RolUsuario = login.Rol;
    }

    public static void Clear()
    {
        IdUsuario = 0;
        NombreUsuario = string.Empty;
        RolUsuario = string.Empty;
        ApiTokenStore.Clear();
    }
}
