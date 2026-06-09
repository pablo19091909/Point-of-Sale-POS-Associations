using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using POS.Api.Models;

namespace POS.Api.Controllers;

[ApiController]
[AuthorizeByDefault]
public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    protected string CurrentUserName => User.FindFirstValue(ClaimTypes.Name) ?? "api";

    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, string message = "OK") =>
        Ok(ApiResponse<T>.Ok(data, message));

    protected ActionResult<ApiResponse> OkResponse(string message = "OK") =>
        Ok(ApiResponse.Ok(message));

    protected ActionResult<ApiResponse<T>> Fail<T>(string message) =>
        BadRequest(ApiResponse<T>.Fail(message));
}

public sealed class AuthorizeByDefaultAttribute : Microsoft.AspNetCore.Authorization.AuthorizeAttribute;
