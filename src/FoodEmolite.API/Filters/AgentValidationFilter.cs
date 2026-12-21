using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Permissions;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FoodEmolite.API.Filters;

public class AgentValidationAttribute : TypeFilterAttribute
{
    public AgentValidationAttribute() : base(typeof(AgentValidationFilter))
    {
    }
}

public static class AgentValidationCode
{
    public const string Unauthorized = "UNAUTHORIZED";
    public const string TokenExpired = "TOKEN_EXPIRED";
    public const string StoreNotFound = "STORE_NOT_FOUND";
    public const string StoreNotApproved = "STORE_NOT_APPROVED";
    public const string StoreHidden = "STORE_HIDDEN";
    public const string PermissionDenied = "PERMISSION_DENIED";
}

public class AgentValidationFilter : IAsyncActionFilter
{
    private readonly IUnitOfWork _unitOfWork;

    public AgentValidationFilter(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            await next();
            return;
        }

        var error = await ValidateAsync(context);

        if (error is not null)
        {
            context.Result = new ObjectResult(new BaseResponse<string>
            {
                IsSuccess = false,
                Message = error.Value.Message,
                Data = error.Value.Code
            })
            {
                StatusCode = error.Value.StatusCode
            };
            return;
        }

        await next();
    }

    private async Task<(int StatusCode, string Code, string Message)?> ValidateAsync(ActionExecutingContext context)
    {
        var user = context.HttpContext.User;
        var queryAccount = _unitOfWork.GetRepository<Account>().Query().AsNoTracking();

        if (user.Identity?.IsAuthenticated != true
            || !long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return (StatusCodes.Status401Unauthorized, AgentValidationCode.Unauthorized, "Bạn chưa đăng nhập");

        if (long.TryParse(user.FindFirstValue("exp"), out var exp)
            && DateTimeOffset.FromUnixTimeSeconds(exp) <= DateTimeOffset.UtcNow)
            return (StatusCodes.Status401Unauthorized, AgentValidationCode.TokenExpired, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại");

        var accountValid = await queryAccount.AnyAsync(x => x.Id == accountId && x.IsActive && !x.IsDeleted);

        if (!accountValid)
            return (StatusCodes.Status401Unauthorized, AgentValidationCode.Unauthorized, "Tài khoản không tồn tại hoặc đã bị khoá");

        var access = await _unitOfWork.GetStoreAccessAsync(accountId);

        if (access is null)
            return (StatusCodes.Status403Forbidden, AgentValidationCode.StoreNotFound, "Bạn chưa có thông tin cửa hàng");

        if (!access.Store.IsApproved)
            return (StatusCodes.Status403Forbidden, AgentValidationCode.StoreNotApproved, "Cửa hàng của bạn chưa được duyệt");

        if (!access.Store.IsActive)
            return (StatusCodes.Status403Forbidden, AgentValidationCode.StoreHidden, "Cửa hàng của bạn đang bị tạm ẩn");

        // Không gắn RequirePermission = chỉ dành cho chủ cửa hàng.
        var required = context.ActionDescriptor.EndpointMetadata.OfType<RequirePermissionAttribute>().LastOrDefault();

        if (!access.HasAny(required?.Codes ?? []))
            return (StatusCodes.Status403Forbidden, AgentValidationCode.PermissionDenied, "Bạn không có quyền thực hiện chức năng này");

        context.HttpContext.Items[typeof(StoreAccess)] = access;

        return null;
    }
}
