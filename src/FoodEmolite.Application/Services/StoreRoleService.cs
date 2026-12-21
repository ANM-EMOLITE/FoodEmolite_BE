using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Application.Permissions;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class StoreRoleService : IStoreRoleService
{
    private const string BeyondOwnPermissionMessage = "Bạn không thể cấp quyền mà chính bạn không có";
    private const string HigherRoleMessage = "Vai trò này có quyền cao hơn quyền của bạn";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IActivityLogService _activityLogService;

    public StoreRoleService(IUnitOfWork unitOfWork, IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _activityLogService = activityLogService;
    }

    public async Task<BaseResponse<List<StoreRoleResponseDto>>> GetAllAsync(long currentUserId)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<List<StoreRoleResponseDto>>.Fail("Store not found");

        var storeRefCode = access.Store.RefCode!;

        await EnsureFixedRolesAsync(storeRefCode);

        var roles = await _unitOfWork.GetRepository<StoreRole>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode && !x.IsDeleted)
            .OrderBy(x => x.FixedCode == null)
            .ThenBy(x => x.Id)
            .ToListAsync();

        var counts = await _unitOfWork.GetRepository<StoreStaff>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode && !x.IsDeleted)
            .GroupBy(x => x.RoleId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        return BaseResponse<List<StoreRoleResponseDto>>.Success(
            roles.Select(x => ToResponse(x, counts.GetValueOrDefault(x.Id), access)).ToList());
    }

    public async Task<BaseResponse<StoreRoleResponseDto>> GetDetailAsync(long currentUserId, long id)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<StoreRoleResponseDto>.Fail("Store not found");

        var role = await FindAsync(access.Store.RefCode!, id);

        if (role is null)
            return BaseResponse<StoreRoleResponseDto>.Fail("Không tìm thấy vai trò");

        return BaseResponse<StoreRoleResponseDto>.Success(ToResponse(role, await CountStaffAsync(role.Id), access));
    }

    public async Task<BaseResponse<string>> CreateAsync(long currentUserId, string refCode, SaveStoreRoleRequestDto request)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<string>.Fail("Store not found");

        var storeRefCode = access.Store.RefCode!;
        var permissions = PermissionCatalog.Normalize(request.Permissions);

        if (!access.HasAll(permissions))
            return BaseResponse<string>.Fail(BeyondOwnPermissionMessage);

        await EnsureFixedRolesAsync(storeRefCode);

        if (await IsNameTakenAsync(storeRefCode, null, request.RoleName))
            return BaseResponse<string>.Fail("Tên vai trò đã tồn tại");

        var role = new StoreRole
        {
            RefCode = refCode,
            StoreRefCode = storeRefCode,
            RoleName = request.RoleName.Trim(),
            Description = NullIfEmpty(request.Description),
            Permissions = permissions,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        };

        await _unitOfWork.GetRepository<StoreRole>().AddAsync(role);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "CREATE_ROLE",
            $"Thêm vai trò \"{role.RoleName}\" ({permissions.Count} quyền)", storeRefCode, targetType: "ROLE", targetId: role.Id);

        return BaseResponse<string>.Success(role.Id.ToString(), "Đã thêm vai trò");
    }

    public async Task<BaseResponse<string>> UpdateAsync(long currentUserId, long id, SaveStoreRoleRequestDto request)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<string>.Fail("Store not found");

        var storeRefCode = access.Store.RefCode!;
        var role = await FindAsync(storeRefCode, id);

        if (role is null)
            return BaseResponse<string>.Fail("Không tìm thấy vai trò");

        if (role.Id == access.RoleId)
            return BaseResponse<string>.Fail("Bạn không thể sửa vai trò mình đang giữ");

        if (!access.HasAll(role.Permissions))
            return BaseResponse<string>.Fail(HigherRoleMessage);

        var permissions = PermissionCatalog.Normalize(request.Permissions);

        if (!access.HasAll(permissions))
            return BaseResponse<string>.Fail(BeyondOwnPermissionMessage);

        var newName = role.FixedCode is null ? request.RoleName.Trim() : role.RoleName;

        if (await IsNameTakenAsync(storeRefCode, id, newName))
            return BaseResponse<string>.Fail("Tên vai trò đã tồn tại");

        var oldName = role.RoleName;
        var added = permissions.Except(role.Permissions).Count();
        var removed = role.Permissions.Except(permissions).Count();

        var changes = new ChangeSummary()
            .Text("Tên", role.RoleName, newName)
            .Text("Mô tả", role.Description, request.Description);

        if (added + removed > 0)
            changes.Note($"Quyền: thêm {added}, bỏ {removed}");

        role.RoleName = newName;
        role.Description = NullIfEmpty(request.Description);
        role.Permissions = permissions;
        role.UpdatedAt = DateTimeHelper.VnNow;
        role.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<StoreRole>().Update(role);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_ROLE",
            changes.Describe($"Cập nhật vai trò \"{oldName}\""), storeRefCode, targetType: "ROLE", targetId: role.Id);

        return BaseResponse<string>.Success("OK", "Đã lưu vai trò");
    }

    public async Task<BaseResponse<string>> DeleteAsync(long currentUserId, long id)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<string>.Fail("Store not found");

        var role = await FindAsync(access.Store.RefCode!, id);

        if (role is null)
            return BaseResponse<string>.Fail("Không tìm thấy vai trò");

        if (role.FixedCode is not null)
            return BaseResponse<string>.Fail("Không thể xoá vai trò cố định");

        if (!access.HasAll(role.Permissions))
            return BaseResponse<string>.Fail(HigherRoleMessage);

        var staffCount = await CountStaffAsync(role.Id);

        if (staffCount > 0)
            return BaseResponse<string>.Fail($"Vai trò đang có {staffCount} nhân viên, hãy chuyển họ sang vai trò khác trước khi xoá");

        role.IsDeleted = true;
        role.UpdatedAt = DateTimeHelper.VnNow;
        role.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<StoreRole>().Update(role);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "DELETE_ROLE",
            $"Xoá vai trò \"{role.RoleName}\"", access.Store.RefCode);

        return BaseResponse<string>.Success("OK", "Đã xoá vai trò");
    }

    /// <summary>Tạo các vai trò cố định cho cửa hàng nếu chưa có (cửa hàng cũ lẫn cửa hàng mới mở).</summary>
    private async Task EnsureFixedRolesAsync(string storeRefCode)
    {
        var repo = _unitOfWork.GetRepository<StoreRole>();

        var existing = await repo.Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode && x.FixedCode != null)
            .Select(x => x.FixedCode)
            .ToListAsync();

        var missing = FixedRoles.All.Where(x => !existing.Contains(x.Code)).ToList();

        if (missing.Count == 0)
            return;

        foreach (var role in missing)
            await repo.AddAsync(new StoreRole
            {
                StoreRefCode = storeRefCode,
                FixedCode = role.Code,
                RoleName = role.Name,
                Description = role.Description,
                Permissions = PermissionCatalog.Normalize(role.Permissions),
                CreatedAt = DateTimeHelper.VnNow
            });

        await _unitOfWork.SaveChangesAsync();
    }

    private Task<StoreRole?> FindAsync(string storeRefCode, long id)
        => _unitOfWork.GetRepository<StoreRole>().FirstOrDefaultAsync(x =>
            x.Id == id &&
            x.StoreRefCode == storeRefCode &&
            !x.IsDeleted);

    private Task<int> CountStaffAsync(long roleId)
        => _unitOfWork.GetRepository<StoreStaff>().Query().CountAsync(x => x.RoleId == roleId && !x.IsDeleted);

    private Task<bool> IsNameTakenAsync(string storeRefCode, long? id, string name)
    {
        var lowerName = name.Trim().ToLower();

        return _unitOfWork.GetRepository<StoreRole>().AnyAsync(x =>
            x.StoreRefCode == storeRefCode &&
            !x.IsDeleted &&
            x.Id != id &&
            x.RoleName.ToLower() == lowerName);
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static StoreRoleResponseDto ToResponse(StoreRole role, int staffCount, StoreAccess access) => new()
    {
        Id = role.Id,
        RoleName = role.RoleName,
        Description = role.Description,
        IsFixed = role.FixedCode is not null,
        StaffCount = staffCount,
        Permissions = role.Permissions,
        CanManage = role.Id != access.RoleId && access.HasAll(role.Permissions)
    };
}
