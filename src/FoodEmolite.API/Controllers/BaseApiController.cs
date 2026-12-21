using FoodEmolite.Application.Permissions;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FoodEmolite.API.Controllers;

public class BaseApiController : ControllerBase
{
    /// <summary>Dùng trong action có AgentValidation, khi một API phục vụ nhiều quyền khác nhau.</summary>
    protected bool HasPermission(string code)
        => HttpContext.Items[typeof(StoreAccess)] is StoreAccess access && access.HasAny(code);

    protected long? CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return string.IsNullOrEmpty(value)
                ? null
                : Convert.ToInt64(value);
        }
    }

    protected string? CurrentUserRefCode
    {
        get
        {
            return User.FindFirstValue(
                "ref_code");
        }
    }

    protected string? CurrentEmail
    {
        get
        {
            return User.FindFirstValue(
                ClaimTypes.Email);
        }
    }
}