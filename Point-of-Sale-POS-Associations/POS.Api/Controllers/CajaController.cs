using Microsoft.AspNetCore.Mvc;
using POS.Api.Data;
using POS.Api.DTOs;
using POS.Api.Models;
using System.Data.SqlClient;

namespace POS.Api.Controllers;

[Route("api/caja")]
public sealed class CajaController : ApiControllerBase
{
    private readonly SqlConnectionFactory _connections;
    public CajaController(SqlConnectionFactory connections) => _connections = connections;

    [HttpPost("ingresos")]
    public ActionResult<ApiResponse> Ingreso(MovimientoCajaRequest request)
    {
        if (request.Monto <= 0) throw new InvalidOperationException("El monto debe ser mayor a cero.");
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("INSERT INTO dbo.ingreso_caja (monto,motivo,fecha,hora,usuario) VALUES (@m,@motivo,@f,@h,@u)", connection);
        command.Parameters.AddWithValue("@m", request.Monto);
        command.Parameters.AddWithValue("@motivo", (object?)request.Motivo ?? DBNull.Value);
        command.Parameters.AddWithValue("@f", DateTime.Today);
        command.Parameters.AddWithValue("@h", DateTime.Now.TimeOfDay);
        command.Parameters.AddWithValue("@u", CurrentUserName);
        command.ExecuteNonQuery();
        return OkResponse("Ingreso registrado.");
    }

    [HttpPost("retiros")]
    public ActionResult<ApiResponse> Retiro(MovimientoCajaRequest request)
    {
        if (request.Monto <= 0) throw new InvalidOperationException("El monto debe ser mayor a cero.");
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("INSERT INTO dbo.retiro_caja (monto,motivo,fecha,hora) VALUES (@m,@motivo,@f,@h)", connection);
        command.Parameters.AddWithValue("@m", request.Monto);
        command.Parameters.AddWithValue("@motivo", (object?)request.Motivo ?? DBNull.Value);
        command.Parameters.AddWithValue("@f", DateTime.Today);
        command.Parameters.AddWithValue("@h", DateTime.Now.TimeOfDay);
        command.ExecuteNonQuery();
        return OkResponse("Retiro registrado.");
    }

    [HttpPost("cierre")]
    public ActionResult<ApiResponse> Cierre(CierreCajaRequest request)
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("INSERT INTO dbo.cierre_caja (fecha,hora,total_efectivo,total_sinpe,total_datafono,observaciones) VALUES (@f,@h,@e,@s,@d,@o)", connection);
        command.Parameters.AddWithValue("@f", DateTime.Today);
        command.Parameters.AddWithValue("@h", DateTime.Now.TimeOfDay);
        command.Parameters.AddWithValue("@e", request.TotalEfectivo);
        command.Parameters.AddWithValue("@s", request.TotalSinpe);
        command.Parameters.AddWithValue("@d", request.TotalDatafono);
        command.Parameters.AddWithValue("@o", (object?)request.Observaciones ?? DBNull.Value);
        command.ExecuteNonQuery();
        return OkResponse("Cierre registrado.");
    }

    [HttpGet("resumen-dia")]
    public ActionResult<ApiResponse<object>> ResumenDia([FromQuery] DateTime? fecha = null)
    {
        var dia = (fecha ?? DateTime.Today).Date;
        using var connection = _connections.CreateOpenConnection();
        double Scalar(string sql)
        {
            using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@f", dia);
            return Convert.ToDouble(cmd.ExecuteScalar() ?? 0);
        }
        var data = new
        {
            Fecha = dia,
            Efectivo = Scalar("SELECT COALESCE(SUM(total),0) FROM dbo.ventas WHERE fecha=@f AND LOWER(metodo_pago)='efectivo'"),
            Ingresos = Scalar("SELECT COALESCE(SUM(monto),0) FROM dbo.ingreso_caja WHERE fecha=@f"),
            Retiros = Scalar("SELECT COALESCE(SUM(monto),0) FROM dbo.retiro_caja WHERE fecha=@f")
        };
        return OkResponse<object>(data);
    }

    [HttpGet("cierres")]
    public ActionResult<ApiResponse<IReadOnlyList<CierreCajaDto>>> Cierres()
    {
        using var connection = _connections.CreateOpenConnection();
        using var command = new SqlCommand("SELECT idCierre,fecha,hora,total_efectivo,total_sinpe,total_datafono,observaciones FROM dbo.cierre_caja ORDER BY fecha DESC,hora DESC", connection);
        var rows = new List<CierreCajaDto>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            rows.Add(new CierreCajaDto(Convert.ToInt32(reader["idCierre"]), Convert.ToDateTime(reader["fecha"]), (TimeSpan)reader["hora"], Convert.ToDecimal(reader["total_efectivo"]), Convert.ToDecimal(reader["total_sinpe"]), Convert.ToDecimal(reader["total_datafono"]), reader["observaciones"] as string));
        return OkResponse<IReadOnlyList<CierreCajaDto>>(rows);
    }
}
