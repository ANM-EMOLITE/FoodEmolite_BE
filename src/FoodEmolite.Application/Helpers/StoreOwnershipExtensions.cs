using FoodEmolite.Application.Permissions;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Helpers;

public static class StoreOwnershipExtensions
{
    /// <summary>Cửa hàng mà tài khoản đang làm việc: là chủ cửa hàng hoặc là nhân viên chưa bị xoá.</summary>
    public static async Task<Store?> GetOwnedStoreAsync(this IUnitOfWork unitOfWork, long accountId)
        => await unitOfWork.GetStoreOfOwnerAsync(accountId)
            ?? await (
                from staff in unitOfWork.GetRepository<StoreStaff>().Query()
                join store in unitOfWork.GetRepository<Store>().Query() on staff.StoreRefCode equals store.RefCode
                where staff.AccountId == accountId && !staff.IsDeleted && !store.IsDeleted
                select store).FirstOrDefaultAsync();

    /// <summary>Chỉ chủ cửa hàng, không tính nhân viên.</summary>
    public static Task<Store?> GetStoreOfOwnerAsync(this IUnitOfWork unitOfWork, long accountId)
        => unitOfWork.GetRepository<Store>().FirstOrDefaultAsync(x =>
            x.OwnerAccountId == accountId &&
            !x.IsDeleted);

    /// <summary>Cửa hàng kèm quyền của tài khoản; null nếu không thuộc cửa hàng nào.</summary>
    public static async Task<StoreAccess?> GetStoreAccessAsync(this IUnitOfWork unitOfWork, long accountId)
    {
        var queryStore = unitOfWork.GetRepository<Store>().Query().AsNoTracking();

        var owned = await queryStore.FirstOrDefaultAsync(x => x.OwnerAccountId == accountId && !x.IsDeleted);

        if (owned is not null)
            return new StoreAccess { Store = owned, IsOwner = true, Permissions = PermissionCatalog.All };

        var access = await (
            from staff in unitOfWork.GetRepository<StoreStaff>().Query().AsNoTracking()
            join store in queryStore on staff.StoreRefCode equals store.RefCode
            join role in unitOfWork.GetRepository<StoreRole>().Query().AsNoTracking() on staff.RoleId equals role.Id
            where staff.AccountId == accountId && !staff.IsDeleted && !store.IsDeleted && !role.IsDeleted
            select new { Store = store, Role = role }).FirstOrDefaultAsync();

        return access is null
            ? null
            : new StoreAccess
            {
                Store = access.Store,
                RoleId = access.Role.Id,
                RoleName = access.Role.RoleName,
                Permissions = access.Role.Permissions.ToHashSet()
            };
    }

    /// <summary>Cửa hàng còn hiển thị cho khách: chưa xoá và không bị admin ẩn.</summary>
    public static Task<bool> IsStoreVisibleAsync(this IUnitOfWork unitOfWork, string? storeRefCode)
        => unitOfWork.GetRepository<Store>().AnyAsync(x =>
            x.RefCode == storeRefCode &&
            x.IsActive &&
            !x.IsDeleted);

    public static async Task<Store?> GetOwnedStoreByRefCodeAsync(this IUnitOfWork unitOfWork, string? accountRefCode)
    {
        if (string.IsNullOrWhiteSpace(accountRefCode))
            return null;

        var account = await unitOfWork.GetRepository<Account>().FirstOrDefaultAsync(x => x.RefCode == accountRefCode);

        return account is null ? null : await unitOfWork.GetOwnedStoreAsync(account.Id);
    }
}
