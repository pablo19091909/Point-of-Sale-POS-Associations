namespace PulperiaPOS.ApiClients;

public sealed record ApiEnvelope<T>(bool Success, string Message, T? Data);
