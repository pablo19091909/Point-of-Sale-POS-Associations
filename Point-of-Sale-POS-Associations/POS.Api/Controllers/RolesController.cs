using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Api.Models;

namespace POS.Api.Controllers;

[Route("api/roles")]
[Authorize(Roles = "Administrador")]
public sealed class RolesController : ApiControllerBase
{
    [HttpGet]
    public ActionResult<ApiResponse<IReadOnlyList<string>>> Get() =>
        OkResponse<IReadOnlyList<string>>(new[] { "Administrador", "Anfitrion" });
}
