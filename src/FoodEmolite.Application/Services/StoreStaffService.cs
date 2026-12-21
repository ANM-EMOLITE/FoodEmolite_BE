using System.Text.RegularExpressions;
using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Application.Permissions;
using FoodEmolite.Application.Validators.Profile;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class StoreStaffService : IStoreStaffService
{
    private const string HigherRoleMessage = "Vai trò của nhân viên này có quyền cao hơn quyền của bạn";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IActivityLogService _activityLogService;

    public StoreStaffService(IUnitOfWork unitOfWork, IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _activityLogService = activityLogService;
    }

    public async Task<BaseTableResponse<StoreStaffResponseDto>> SearchAsync(long currentUserId, BaseSearchRequest<StoreStaffSearchRequest> request)
    {
        request.Page = request.Page <= 0 ? 1 : request.Page;
        request.PageSize = request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 1000);

        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return new BaseTableResponse<StoreStaffResponseDto> { Items = [], Page = request.Page, PageSize = request.PageSize };

        var search = request.SearchParams;
        var query = QueryStaff(access.Store.RefCode!).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search?.Keyword))
        {
            var keyword = search.Keyword.Trim().ToLower();
            query = query.Where(x =>
                x.Staff.StaffCode.ToLower().Contains(keyword) ||
                x.Account.Username.ToLower().Contains(keyword) ||
                x.Profile.FullName.ToLower().Contains(keyword) ||
                (x.Profile.PhoneNumber != null && x.Profile.PhoneNumber.Contains(keyword)));
        }

        if (search?.RoleId is long roleId)
            query = query.Where(x => x.Staff.RoleId == roleId);

        var totalRecords = await query.CountAsync();

        var rows = await query
            .OrderByDescending(x => x.Staff.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return new BaseTableResponse<StoreStaffResponseDto>
        {
            Items = rows.Select(x => ToResponse(x, currentUserId, access)).ToList(),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<BaseResponse<StoreStaffResponseDto>> GetDetailAsync(long currentUserId, long id)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<StoreStaffResponseDto>.Fail("Store not found");

        var row = await QueryStaff(access.Store.RefCode!).AsNoTracking().FirstOrDefaultAsync(x => x.Staff.Id == id);

        return row is null
            ? BaseResponse<StoreStaffResponseDto>.Fail("Không tìm thấy nhân viên")
            : BaseResponse<StoreStaffResponseDto>.Success(ToResponse(row, currentUserId, access));
    }

    public async Task<BaseResponse<string>> CreateAsync(long currentUserId, SaveStoreStaffRequestDto request)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<string>.Fail("Store not found");

        var username = request.Username?.Trim() ?? string.Empty;

        if (!Regex.IsMatch(username, "^[a-zA-Z0-9._]{3,50}$"))
            return BaseResponse<string>.Fail("Tên đăng nhập từ 3 đến 50 ký tự, chỉ gồm chữ không dấu, số, dấu . và _");

        if (string.IsNullOrEmpty(request.Password))
            return BaseResponse<string>.Fail("Vui lòng nhập mật khẩu");

        var storeRefCode = access.Store.RefCode!;
        var (role, roleError) = await FindAssignableRoleAsync(access, request.RoleId);

        if (role is null)
            return BaseResponse<string>.Fail(roleError!);

        var repoAccount = _unitOfWork.GetRepository<Account>();
        var lowerUsername = username.ToLower();

        if (await repoAccount.AnyAsync(x => x.Username.ToLower() == lowerUsername))
            return BaseResponse<string>.Fail("Tên đăng nhập đã tồn tại");

        if (await IsEmailTakenAsync(null, request.Email))
            return BaseResponse<string>.Fail("Email đã được sử dụng");

        var now = DateTimeHelper.VnNow;
        var accountRefCode = Guid.NewGuid().ToString().ToUpper();
        var fullName = request.FullName.Trim();

        var account = new Account
        {
            RefCode = accountRefCode,
            Username = username,
            Email = request.Email.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = AccountRole.Staff,
            CreatedAt = now,
            CreatedBy = currentUserId
        };

        await repoAccount.AddAsync(account);
        await _unitOfWork.SaveChangesAsync();

        await _unitOfWork.GetRepository<AccountProfile>().AddAsync(new AccountProfile
        {
            RefCode = accountRefCode,
            AccountId = account.Id,
            FullName = fullName,
            PhoneNumber = ProfileRules.NormalizePhone(request.PhoneNumber),
            CreatedAt = now,
            CreatedBy = currentUserId
        });

        var repoStaff = _unitOfWork.GetRepository<StoreStaff>();
        var count = await repoStaff.Query().CountAsync(x => x.StoreRefCode == storeRefCode);

        var staff = new StoreStaff
        {
            RefCode = accountRefCode,
            StoreRefCode = storeRefCode,
            AccountId = account.Id,
            RoleId = role.Id,
            StaffCode = $"NV{count + 1:D3}",
            CreatedAt = now,
            CreatedBy = currentUserId
        };

        await repoStaff.AddAsync(staff);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "CREATE_STAFF",
            $"Thêm nhân viên \"{fullName}\" ({staff.StaffCode}), vai trò {role.RoleName}", storeRefCode, targetType: "STAFF", targetId: staff.Id);

        return BaseResponse<string>.Success(staff.StaffCode, "Đã thêm nhân viên");
    }

    public async Task<BaseResponse<string>> UpdateAsync(long currentUserId, long id, SaveStoreStaffRequestDto request)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<string>.Fail("Store not found");

        var row = await QueryStaff(access.Store.RefCode!).FirstOrDefaultAsync(x => x.Staff.Id == id);

        if (row is null)
            return BaseResponse<string>.Fail("Không tìm thấy nhân viên");

        if (!access.HasAll(row.Role.Permissions))
            return BaseResponse<string>.Fail(HigherRoleMessage);

        var role = row.Role;

        if (request.RoleId != row.Staff.RoleId)
        {
            if (row.Staff.AccountId == currentUserId)
                return BaseResponse<string>.Fail("Bạn không thể tự đổi vai trò của mình");

            var (newRole, roleError) = await FindAssignableRoleAsync(access, request.RoleId);

            if (newRole is null)
                return BaseResponse<string>.Fail(roleError!);

            role = newRole;
        }

        if (await IsEmailTakenAsync(row.Account.Id, request.Email))
            return BaseResponse<string>.Fail("Email đã được sử dụng");

        var now = DateTimeHelper.VnNow;
        var phone = ProfileRules.NormalizePhone(request.PhoneNumber);
        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();
        var oldName = row.Profile.FullName;

        var changes = new ChangeSummary()
            .Text("Họ tên", row.Profile.FullName, fullName)
            .Text("SĐT", row.Profile.PhoneNumber, phone)
            .Text("Email", row.Account.Email, email)
            .Text("Vai trò", row.Role.RoleName, role.RoleName);

        row.Account.Email = email;

        if (!string.IsNullOrEmpty(request.Password))
        {
            row.Account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            changes.Note("Đặt lại mật khẩu");
        }

        row.Account.UpdatedAt = now;
        row.Account.UpdatedBy = currentUserId;
        _unitOfWork.GetRepository<Account>().Update(row.Account);

        row.Profile.FullName = fullName;
        row.Profile.PhoneNumber = phone;
        row.Profile.UpdatedAt = now;
        row.Profile.UpdatedBy = currentUserId;
        _unitOfWork.GetRepository<AccountProfile>().Update(row.Profile);

        row.Staff.RoleId = role.Id;
        row.Staff.UpdatedAt = now;
        row.Staff.UpdatedBy = currentUserId;
        _unitOfWork.GetRepository<StoreStaff>().Update(row.Staff);

        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_STAFF",
            changes.Describe($"Cập nhật nhân viên \"{oldName}\""), access.Store.RefCode, targetType: "STAFF", targetId: row.Staff.Id);

        return BaseResponse<string>.Success("OK", "Đã lưu nhân viên");
    }

    public async Task<BaseResponse<string>> DeleteAsync(long currentUserId, long id)
    {
        var access = await _unitOfWork.GetStoreAccessAsync(currentUserId);

        if (access is null)
            return BaseResponse<string>.Fail("Store not found");

        var row = await QueryStaff(access.Store.RefCode!).FirstOrDefaultAsync(x => x.Staff.Id == id);

        if (row is null)
            return BaseResponse<string>.Fail("Không tìm thấy nhân viên");

        if (row.Staff.AccountId == currentUserId)
            return BaseResponse<string>.Fail("Bạn không thể xoá chính mình");

        if (!access.HasAll(row.Role.Permissions))
            return BaseResponse<string>.Fail(HigherRoleMessage);

        var now = DateTimeHelper.VnNow;

        // Xoá mềm cả tài khoản: không đăng nhập được nữa, phiên đang mở cũng bị chặn; đơn hàng và lịch sử vẫn giữ.
        row.Staff.IsDeleted = true;
        row.Staff.UpdatedAt = now;
        row.Staff.UpdatedBy = currentUserId;
        _unitOfWork.GetRepository<StoreStaff>().Update(row.Staff);

        row.Account.IsDeleted = true;
        row.Account.UpdatedAt = now;
        row.Account.UpdatedBy = currentUserId;
        _unitOfWork.GetRepository<Account>().Update(row.Account);

        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "DELETE_STAFF",
            $"Xoá nhân viên \"{row.Profile.FullName}\" ({row.Staff.StaffCode})", access.Store.RefCode);

        return BaseResponse<string>.Success("OK", "Đã xoá nhân viên");
    }

    private IQueryable<StaffRow> QueryStaff(string storeRefCode)
        => from staff in _unitOfWork.GetRepository<StoreStaff>().Query()
           join account in _unitOfWork.GetRepository<Account>().Query() on staff.AccountId equals account.Id
           join profile in _unitOfWork.GetRepository<AccountProfile>().Query() on staff.AccountId equals profile.AccountId
           join role in _unitOfWork.GetRepository<StoreRole>().Query() on staff.RoleId equals role.Id
           where staff.StoreRefCode == storeRefCode && !staff.IsDeleted
           select new StaffRow { Staff = staff, Account = account, Role = role, Profile = profile };

    private async Task<(StoreRole? Role, string? Error)> FindAssignableRoleAsync(StoreAccess access, long roleId)
    {
        var role = await _unitOfWork.GetRepository<StoreRole>().FirstOrDefaultAsync(x =>
            x.Id == roleId &&
            x.StoreRefCode == access.Store.RefCode &&
            !x.IsDeleted);

        if (role is null)
            return (null, "Vai trò không tồn tại");

        return access.HasAll(role.Permissions)
            ? (role, null)
            : (null, "Bạn không thể gán vai trò có quyền cao hơn quyền của bạn");
    }

    private Task<bool> IsEmailTakenAsync(long? accountId, string email)
    {
        var lowerEmail = email.Trim().ToLower();

        return _unitOfWork.GetRepository<Account>().AnyAsync(x => x.Id != accountId && x.Email.ToLower() == lowerEmail);
    }

    private static StoreStaffResponseDto ToResponse(StaffRow row, long currentUserId, StoreAccess access) => new()
    {
        Id = row.Staff.Id,
        StaffCode = row.Staff.StaffCode,
        FullName = row.Profile.FullName,
        PhoneNumber = row.Profile.PhoneNumber,
        Email = row.Account.Email,
        Username = row.Account.Username,
        RoleId = row.Role.Id,
        RoleName = row.Role.RoleName,
        CreatedAt = row.Staff.CreatedAt,
        IsSelf = row.Staff.AccountId == currentUserId,
        CanManage = access.HasAll(row.Role.Permissions)
    };

    private sealed class StaffRow
    {
        public StoreStaff Staff { get; init; } = null!;
        public Account Account { get; init; } = null!;
        public StoreRole Role { get; init; } = null!;
        public AccountProfile Profile { get; init; } = null!;
    }
}
