namespace POS.Api.DTOs;

public sealed record ProductoDto(string IdProducto, string Nombre, string? Proveedor, decimal Costo, decimal Precio, int Stock, int Vendido);
public sealed record ProductoRequest(string IdProducto, string Nombre, string? Proveedor, decimal Costo, decimal Precio, int Stock, int Vendido);
