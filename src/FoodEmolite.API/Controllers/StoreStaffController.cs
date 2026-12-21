using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Application.Permissions;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/store-staffs")]
public class StoreStaffController : BaseApiController
{
    private readonly IStoreStaffService _storeStaffService;

    public StoreStaffController(IStoreStaffService storeStaffService)
    {
        _storeStaffService = storeStaffService;
    }

    [RequirePermission(Permission.StaffView)]
    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] BaseSearchRequest<StoreStaffSearchRequest> request)
        => Ok(await _storeStaffService.SearchAsync(CurrentUserId!.Value, request));

    [RequirePermission(Permission.StaffDetail)]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetDetail(long id)
        => Ok(await _storeStaffService.GetDetailAsync(CurrentUserId!.Value, id));

    [RequirePermission(Permission.StaffCreate)]
    [Transactional]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveStoreStaffRequestDto request)
        => Ok(await _storeStaffService.CreateAsync(CurrentUserId!.Value, request));

    [RequirePermission(Permission.StaffUpdate)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] SaveStoreStaffRequestDto request)
        => Ok(await _storeStaffService.UpdateAsync(CurrentUserId!.Value, id, request));

    [RequirePermission(Permission.StaffDelete)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
        => Ok(await _storeStaffService.DeleteAsync(CurrentUserId!.Value, id));
}
