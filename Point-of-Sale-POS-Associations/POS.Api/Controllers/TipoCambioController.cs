using Microsoft.AspNetCore.Mvc;
using POS.Api.Models;

namespace POS.Api.Controllers;

[Route("api/tipo-cambio")]
public sealed class TipoCambioController : ApiControllerBase
{
    [HttpGet("hoy")]
    public ActionResult<ApiResponse<object>> Hoy() =>
        BadRequest(ApiResponse<object>.Fail("No existe tabla real de tipo de cambio en Azure SQL. Requiere fase SQL antes de persistirlo."));

    [HttpPost]
    public ActionResult<ApiResponse> Guardar(object request) =>
        BadRequest(ApiResponse.Fail("No existe tabla real de tipo de cambio en Azure SQL. Requiere fase SQL antes de persistirlo."));
}
