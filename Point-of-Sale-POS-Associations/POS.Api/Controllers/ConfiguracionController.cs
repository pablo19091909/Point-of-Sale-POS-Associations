using Microsoft.AspNetCore.Mvc;
using POS.Api.Models;

namespace POS.Api.Controllers;

[Route("api/configuracion")]
public sealed class ConfiguracionController : ApiControllerBase
{
    [HttpGet("general")]
    public ActionResult<ApiResponse<object>> General(IConfiguration configuration) =>
        OkResponse<object>(new
        {
            Sistema = configuration["AppSettings:Sistema"] ?? "POS Asociacion Empleados",
            Ambiente = configuration["AppSettings:Ambiente"] ?? "Desarrollo"
        });
}
