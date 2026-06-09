using Microsoft.AspNetCore.Mvc;
using POS.Api.Models;

namespace POS.Api.Controllers;

[Route("api/metodos-pago")]
public sealed class MetodosPagoController : ApiControllerBase
{
    [HttpGet]
    public ActionResult<ApiResponse<IReadOnlyList<object>>> Get() =>
        OkResponse<IReadOnlyList<object>>(new object[]
        {
            new { Nombre = "Consumo Interno", RequiereComprobante = false, RequiereVoucher = false },
            new { Nombre = "Efectivo", RequiereComprobante = false, RequiereVoucher = false },
            new { Nombre = "SINPE", RequiereComprobante = true, RequiereVoucher = false },
            new { Nombre = "Datafono", RequiereComprobante = false, RequiereVoucher = true },
            new { Nombre = "Saldo Cliente", RequiereComprobante = false, RequiereVoucher = false }
        });
}
