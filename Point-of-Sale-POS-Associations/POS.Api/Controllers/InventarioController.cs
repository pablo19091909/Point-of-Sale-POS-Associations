using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/inventario")]
public sealed class InventarioController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public InventarioController(SqlConnectionFactory connections) => _connections = connections;

    [HttpGet]
    public ActionResult<ApiResponse<IReadOnlyList<ProductoDto>>> Get([FromQuery] string? busqueda = null)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand(@"
SELECT idProducto, nombre, proveedor, costo, precio, stock, vendido
FROM dbo.inventario
WHERE @q = '' OR idProducto LIKE @like OR nombre LIKE @like
ORDER BY nombre;", connection);
        command.Parameters.AddWithValue("@q", busqueda ?? string.Empty);
        command.Parameters.AddWithValue("@like", $"%{busqueda ?? string.Empty}%");
        return OkResponse<IReadOnlyList<ProductoDto>>(ReadProductos(command));
    }

    [HttpGet("{idProducto}")]
    public ActionResult<ApiResponse<ProductoDto>> GetById(string idProducto)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idProducto, nombre, proveedor, costo, precio, stock, vendido FROM dbo.inventario WHERE idProducto=@id", connection);
        command.Parameters.AddWithValue("@id", idProducto);
        var item = ReadProductos(command).FirstOrDefault();
        return item is null ? NotFound(ApiResponse<ProductoDto>.Fail("Producto no encontrado.")) : OkResponse(item);
    }

    [HttpPost]
    public ActionResult<ApiResponse> Create(ProductoRequest request)
    {
        Validate(request);
        using var connection = _connections.CreateOpenConnection();
        using var exists = new SqlCommand("SELECT COUNT(*) FROM dbo.inventario WHERE idProducto=@id", connection);
        exists.Parameters.AddWithValue("@id", request.IdProducto.Trim());
        if (Convert.ToInt32(exists.ExecuteScalar()) > 0) throw new InvalidOperationException("Ya existe un producto con ese codigo.");

        using var command = new SqlCommand("INSERT INTO dbo.inventario (idProducto,nombre,proveedor,costo,precio,stock,vendido) VALUES (@id,@n,@p,@c,@pr,@s,@v)", connection);
        AddParams(command, request);
        command.ExecuteNonQuery();
        return CreatedAtAction(nameof(GetById), new { idProducto = request.IdProducto }, ApiResponse.Ok("Producto creado."));
    }

    [HttpPut("{idProducto}")]
    public ActionResult<ApiResponse> Update(string idProducto, ProductoRequest request)
    {
        Validate(request);
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("UPDATE dbo.inventario SET nombre=@n, proveedor=@p, costo=@c, precio=@pr, stock=@s, vendido=@v WHERE idProducto=@id", connection);
        AddParams(command, request with { IdProducto = idProducto });
        return command.ExecuteNonQuery() == 0 ? NotFound(ApiResponse.Fail("Producto no encontrado.")) : OkResponse("Producto actualizado.");
    }

    [HttpDelete("{idProducto}")]
    public ActionResult<ApiResponse> Delete(string idProducto)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("DELETE FROM dbo.inventario WHERE idProducto=@id", connection);
        command.Parameters.AddWithValue("@id", idProducto);
        return command.ExecuteNonQuery() == 0 ? NotFound(ApiResponse.Fail("Producto no encontrado.")) : OkResponse("Producto eliminado.");
    }

    [HttpGet("bajo-stock")]
    public ActionResult<ApiResponse<IReadOnlyList<ProductoDto>>> BajoStock([FromQuery] int limite = 5)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idProducto, nombre, proveedor, costo, precio, stock, vendido FROM dbo.inventario WHERE stock <= @limite ORDER BY stock ASC", connection);
        command.Parameters.AddWithValue("@limite", limite);
        return OkResponse<IReadOnlyList<ProductoDto>>(ReadProductos(command));
    }

    private static void Validate(ProductoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdProducto)) throw new InvalidOperationException("El codigo del producto es obligatorio.");
        if (string.IsNullOrWhiteSpace(request.Nombre)) throw new InvalidOperationException("El nombre del producto es obligatorio.");
        if (request.Costo < 0 || request.Precio < 0 || request.Stock < 0 || request.Vendido < 0) throw new InvalidOperationException("Los valores numericos no pueden ser negativos.");
    }

    private static void AddParams(SqlCommand command, ProductoRequest request)
    {
        command.Parameters.AddWithValue("@id", request.IdProducto.Trim());
        command.Parameters.AddWithValue("@n", request.Nombre.Trim());
        command.Parameters.AddWithValue("@p", (object?)request.Proveedor ?? DBNull.Value);
        command.Parameters.AddWithValue("@c", request.Costo);
        command.Parameters.AddWithValue("@pr", request.Precio);
        command.Parameters.AddWithValue("@s", request.Stock);
        command.Parameters.AddWithValue("@v", request.Vendido);
    }

    private static List<ProductoDto> ReadProductos(SqlCommand command)
    {
        var items = new List<ProductoDto>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            items.Add(new ProductoDto(reader["idProducto"].ToString() ?? "", reader["nombre"].ToString() ?? "", reader["proveedor"] as string, Convert.ToDecimal(reader["costo"]), Convert.ToDecimal(reader["precio"]), Convert.ToInt32(reader["stock"]), Convert.ToInt32(reader["vendido"])));
        return items;
    }
}
