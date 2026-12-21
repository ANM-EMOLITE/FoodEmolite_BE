using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.StoreFood;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/store-foods")]
public class StoreFoodController : BaseApiController
{
    private readonly IStoreFoodService _storeFoodService;

    public StoreFoodController(IStoreFoodService storeFoodService)
    {
        _storeFoodService = storeFoodService;
    }

    [RequirePermission(Permission.ProductCreate)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateStoreFoodRequestDto request)
    {
        var result = await _storeFoodService.CreateAsync(CurrentUserRefCode, request);
        return Ok(result);
    }

    [RequirePermission(Permission.ProductCreate, Permission.ProductUpdate)]
    [HttpGet("check-product-code")]
    public async Task<IActionResult> CheckProductCode([FromQuery] string productCode, [FromQuery] long? excludeId)
    {
        var result = await _storeFoodService.CheckProductCodeExistsAsync(CurrentUserRefCode, productCode, excludeId);
        return Ok(result);
    }

    [RequirePermission(Permission.ProductCreate)]
    [HttpPost("bulk")]
    public async Task<IActionResult> CreateBulk([FromBody] CreateBulkStoreFoodRequestDto request)
    {
        var result = await _storeFoodService.CreateBulkAsync(CurrentUserRefCode, request);
        return Ok(result);
    }

    [RequirePermission(Permission.ProductUpdate, Permission.ProductToggle)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, UpdateStoreFoodRequestDto request)
    {
        var result = HasPermission(Permission.ProductUpdate)
            ? await _storeFoodService.UpdateAsync(CurrentUserRefCode, id, request, HasPermission(Permission.ProductToggle))
            : await _storeFoodService.SetAvailabilityAsync(CurrentUserRefCode, id, request.IsAvailable);
        return Ok(result);
    }

    [RequirePermission(Permission.ProductDelete)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _storeFoodService.DeleteAsync(CurrentUserRefCode, id);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetDetail(long id)
    {
        var result = await _storeFoodService.GetDetailAsync(id, CurrentUserId);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("store")]
    public async Task<IActionResult> GetByStoreRefCode([FromBody] BaseSearchRequest<GetStoreFoodsRequest> request)
    {
        var result = await _storeFoodService.GetByStoreRefCodeAsync(request, CurrentUserId);

        return Ok(result);
    }
}