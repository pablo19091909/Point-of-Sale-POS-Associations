using Microsoft.AspNetCore.Mvc;
using POS.Api.Models;

namespace POS.Api.Controllers;

[Route("api/auditoria")]
public sealed class AuditoriaController : ApiControllerBase
{
    [HttpGet]
    public ActionResult<ApiResponse<object>> Get() =>
        BadRequest(ApiResponse<object>.Fail("No existe tabla real de auditoria. La API registra usuario en operaciones cuando la tabla destino lo permite."));
}
