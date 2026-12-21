using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Application.Permissions;
using FoodEmolite.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/store-roles")]
public class StoreRoleController : BaseApiController
{
    private readonly IStoreRoleService _storeRoleService;

    public StoreRoleController(IStoreRoleService storeRoleService)
    {
        _storeRoleService = storeRoleService;
    }

    /// <summary>Cây quyền cố định của hệ thống.</summary>
    [RequirePermission(Permission.RoleView, Permission.StaffView)]
    [HttpGet("permissions")]
    public IActionResult GetPermissions()
        => Ok(BaseResponse<IReadOnlyList<PermissionGroup>>.Success(PermissionCatalog.Groups));

    [RequirePermission(Permission.RoleView, Permission.StaffView)]
    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _storeRoleService.GetAllAsync(CurrentUserId!.Value));

    [RequirePermission(Permission.RoleDetail)]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetDetail(long id)
        => Ok(await _storeRoleService.GetDetailAsync(CurrentUserId!.Value, id));

    [RequirePermission(Permission.RoleCreate)]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveStoreRoleRequestDto request)
        => Ok(await _storeRoleService.CreateAsync(CurrentUserId!.Value, CurrentUserRefCode!, request));

    [RequirePermission(Permission.RoleUpdate)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] SaveStoreRoleRequestDto request)
        => Ok(await _storeRoleService.UpdateAsync(CurrentUserId!.Value, id, request));

    [RequirePermission(Permission.RoleDelete)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
        => Ok(await _storeRoleService.DeleteAsync(CurrentUserId!.Value, id));
}
