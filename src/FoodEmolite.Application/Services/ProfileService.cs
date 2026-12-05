using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Common;
using FoodEmolite.Application.DTOs.Profile;
using FoodEmolite.Application.DTOs.Store;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace FoodEmolite.Application.Services;

public class ProfileService : IProfileService
{
    private static readonly System.Text.RegularExpressions.Regex VnPhoneRegex = new(@"^(0|\+84)\d{9,10}$");
    private const int MaxBankAccounts = 5;
    private static readonly string[] Genders = ["Nam", "Nữ", "Khác"];

    private readonly IUnitOfWork _unitOfWork;
    private readonly ICloudinaryService _cloudinaryService;

    public ProfileService(
        IUnitOfWork unitOfWork,
        ICloudinaryService cloudinaryService)
    {
        _unitOfWork = unitOfWork;
        _cloudinaryService = cloudinaryService;
    }

    public async Task<BaseResponse<MyProfileResponseDto>> GetMyProfileAsync(long currentUserId)
    {
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoBank = _unitOfWork.GetRepository<BankAccount>();
        var repoStore = _unitOfWork.GetRepository<Store>();

        var account = await repoAccount.FirstOrDefaultAsync(x =>
            x.Id == currentUserId &&
            !x.IsDeleted);

        if (account is null)
            return BaseResponse<MyProfileResponseDto>.Fail("Account not found");

        var profile = await repoProfile.FirstOrDefaultAsync(x =>
            x.AccountId == currentUserId);

        var bankAccounts = await repoBank
            .Query()
            .AsNoTracking()
            .Where(x =>
                x.AccountId == currentUserId &&
                x.IsActive)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync();

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.OwnerAccountId == currentUserId &&
            !x.IsDeleted);

        return BaseResponse<MyProfileResponseDto>.Success(
            new MyProfileResponseDto
            {
                Account = new AccountDto
                {
                    Id = account.Id,
                    RefCode = account.RefCode,
                    Username = account.Username,
                    Email = account.Email,
                    Role = account.Role,
                    IsActive = account.IsActive
                },

                Profile = profile == null
                    ? null
                    : new AccountProfileDto
                    {
                        FullName = profile.FullName,
                        PhoneNumber = profile.PhoneNumber,
                        Gender = profile.Gender,
                        DateOfBirth = profile.DateOfBirth,
                        Address = profile.Address,
                        AvatarUrl = !string.IsNullOrWhiteSpace(profile.AvatarUrl)
                            ? _cloudinaryService.BuildImageUrl(profile.AvatarUrl)
                            : null
                    },

                BankAccounts = bankAccounts
                    .Select(x => new BankAccountDto
                    {
                        Id = x.Id,
                        BankName = x.BankName,
                        BankCode = x.BankCode,
                        AccountNumber = x.AccountNumber,
                        AccountHolderName = x.AccountHolderName,
                        IsDefault = x.IsDefault,
                        IsActive = x.IsActive
                    })
                    .ToList(),

                Store = store == null
                    ? null
                    : new StoreResponseDto
                    {
                        Id = store.Id,
                        RefCode = store.RefCode,
                        OwnerAccountId = store.OwnerAccountId,
                        StoreName = store.StoreName,
                        ThumbnailUrl = !string.IsNullOrWhiteSpace(store.ThumbnailUrl)
                            ? _cloudinaryService.BuildImageUrl(store.ThumbnailUrl)
                            : null,
                        PhoneNumber = store.PhoneNumber,
                        Address = store.Address,
                        Description = store.Description,
                        IsActive = store.IsActive,
                        IsApproved = store.IsApproved,
                        AllowCash = store.AllowCash,
                        AllowBankTransfer = store.AllowBankTransfer,
                        CreatedAt = store.CreatedAt
                    }
            });
    }

    public async Task<BaseResponse<GuestProfileResponseDto>> GetGuestProfileAsync(string deviceId)
    {
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        if (string.IsNullOrWhiteSpace(deviceId))
            return BaseResponse<GuestProfileResponseDto>.Success(null);

        var customer = await repoCustomer.FirstOrDefaultAsync(x =>
            x.DeviceId == deviceId && x.LinkedAccountId == null);

        if (customer is null)
            return BaseResponse<GuestProfileResponseDto>.Success(null);

        return BaseResponse<GuestProfileResponseDto>.Success(
            new GuestProfileResponseDto
            {
                CustomerId = customer.Id,
                CustomerName = customer.CustomerName
            });
    }

    public async Task<BaseResponse<GuestProfileResponseDto>> UpdateGuestProfile(UpdateGuestProfileRequestDto request)
    {
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        var customer = await repoCustomer.FirstOrDefaultAsync(x =>
            x.DeviceId == request.DeviceId && x.LinkedAccountId == null);

        if (customer is null)
            return BaseResponse<GuestProfileResponseDto>.Fail("Không tìm thấy khách hàng.");

        customer.CustomerName = request.CustomerName.Trim();
        customer.UpdatedAt = DateTimeHelper.VnNow;

        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<GuestProfileResponseDto>.Success(
            new GuestProfileResponseDto
            {
                CustomerId = customer.Id,
                CustomerName = customer.CustomerName
            });
    }

    public async Task<BaseResponse<StorePaymentInfoResponseDto>> GetStorePaymentInfoAsync(string orderCode)
    {
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var repoStore = _unitOfWork.GetRepository<Store>();
        var repoBank = _unitOfWork.GetRepository<BankAccount>();

        var order = await repoOrder.FirstOrDefaultAsync(x =>
            x.OrderCode == orderCode &&
            !x.IsDelete);

        if (order is null)
            return BaseResponse<StorePaymentInfoResponseDto>.Fail("Order not found");

        if (order.OrderStatus == OrderStatus.Cancelled || order.OrderStatus == OrderStatus.Refunded)
            return BaseResponse<StorePaymentInfoResponseDto>.Fail("Đơn hàng đã bị hủy");

        if (order.PaymentMethod == "CASH")
            return BaseResponse<StorePaymentInfoResponseDto>.Fail("Đơn hàng thanh toán bằng tiền mặt");

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.RefCode == order.StoreRefCode &&
            x.IsActive &&
            !x.IsDeleted);

        if (store is null)
            return BaseResponse<StorePaymentInfoResponseDto>.Fail("Store not found");

        var bankAccount = await repoBank.FirstOrDefaultAsync(x =>
            x.AccountId == store.OwnerAccountId &&
            x.IsActive &&
            x.IsDefault);

        if (bankAccount is null)
            return BaseResponse<StorePaymentInfoResponseDto>.Fail("Bank account not found");

        var accountName = Uri.EscapeDataString(bankAccount.AccountHolderName ?? "");
        // SePay chỉ nhận được giao dịch VietinBank khi nội dung bắt đầu bằng SEVQR
        var content = bankAccount.BankCode == "ICB" && await _unitOfWork.GetRepository<SePayLink>().AnyAsync(x => x.StoreRefCode == store.RefCode)
            ? $"SEVQR {order.OrderCode}"
            : order.OrderCode;
        var addInfo = Uri.EscapeDataString(content);
        var amount = Math.Round(order.TotalAmount, 0);

        var vietQrUrl =
            $"https://img.vietqr.io/image/{bankAccount.BankCode}-{bankAccount.AccountNumber}-compact2.png?amount={amount}&addInfo={addInfo}&accountName={accountName}";

        return BaseResponse<StorePaymentInfoResponseDto>.Success(
            new StorePaymentInfoResponseDto
            {
                StoreId = store.Id,
                StoreRefCode = store.RefCode,
                StoreName = store.StoreName,
                BankAccountId = bankAccount.Id,
                BankName = bankAccount.BankName,
                BankCode = bankAccount.BankCode,
                AccountNumber = bankAccount.AccountNumber,
                AccountHolderName = bankAccount.AccountHolderName,
                TransferContent = content,
                Amount = order.TotalAmount,
                VietQrUrl = vietQrUrl
            });
    }

    public async Task<BaseResponse<AccountProfileDto>> CreateAccountProfileAsync(long currentUserId, string currentUserRefCode, CreateAccountProfileRequestDto request)
    {
        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();

        var existed = await repoProfile.FirstOrDefaultAsync(x =>
            x.AccountId == currentUserId);

        if (existed is not null)
            return BaseResponse<AccountProfileDto>.Fail("Profile already exists");

        var error = ValidateProfile(request.FullName, request.PhoneNumber, request.Gender, request.DateOfBirth, request.Address);
        if (error != null)
            return BaseResponse<AccountProfileDto>.Fail(error);

        string? avatarFileRefCode = null;

        if (request.AvatarUrl != null && request.AvatarUrl.Length > 0)
        {
            var uploadResult = await _cloudinaryService.UploadStoreImageAsync(
                request.AvatarUrl);

            if (!uploadResult.IsSuccess)
                return BaseResponse<AccountProfileDto>.Fail(uploadResult.Message);

            avatarFileRefCode = uploadResult.Data;
        }

        var profile = new AccountProfile
        {
            RefCode = currentUserRefCode,
            AccountId = currentUserId,
            FullName = request.FullName.Trim(),
            PhoneNumber = NormalizePhone(request.PhoneNumber),
            Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender.Trim(),
            DateOfBirth = request.DateOfBirth,
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            AvatarUrl = avatarFileRefCode,
            CreatedBy = currentUserId
        };

        await repoProfile.AddAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<AccountProfileDto>.Success(new AccountProfileDto
        {
            Id = profile.Id,
            RefCode = profile.RefCode,
            AccountId = profile.AccountId,
            FullName = profile.FullName,
            PhoneNumber = profile.PhoneNumber,
            Gender = profile.Gender,
            DateOfBirth = profile.DateOfBirth,
            Address = profile.Address,
            AvatarUrl = !string.IsNullOrWhiteSpace(profile.AvatarUrl)
                ? _cloudinaryService.BuildImageUrl(profile.AvatarUrl)
                : null
        });
    }

    public async Task<BaseResponse<AccountProfileDto>> UpdateAccountProfileAsync(long currentUserId, string currentUserRefCode, UpdateAccountProfileRequestDto request)
    {
        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();

        var profile = await repoProfile.FirstOrDefaultAsync(x =>
            x.AccountId == currentUserId);

        if (profile is null)
            return BaseResponse<AccountProfileDto>.Fail("Profile not found");

        var error = ValidateProfile(request.FullName, request.PhoneNumber, request.Gender, request.DateOfBirth, request.Address);
        if (error != null)
            return BaseResponse<AccountProfileDto>.Fail(error);

        if (request.AvatarUrl != null && request.AvatarUrl.Length > 0)
        {
            var uploadResult = await _cloudinaryService.UploadStoreImageAsync(
                request.AvatarUrl);

            if (!uploadResult.IsSuccess)
                return BaseResponse<AccountProfileDto>.Fail(uploadResult.Message);

            profile.AvatarUrl = uploadResult.Data;
        }

        profile.RefCode = currentUserRefCode;
        profile.FullName = request.FullName.Trim();
        profile.PhoneNumber = NormalizePhone(request.PhoneNumber);
        profile.Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender.Trim();
        profile.DateOfBirth = request.DateOfBirth;
        profile.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        profile.UpdatedAt = DateTimeHelper.VnNow;
        profile.UpdatedBy = currentUserId;

        repoProfile.Update(profile);
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<AccountProfileDto>.Success(new AccountProfileDto
        {
            Id = profile.Id,
            RefCode = profile.RefCode,
            AccountId = profile.AccountId,
            FullName = profile.FullName,
            PhoneNumber = profile.PhoneNumber,
            Gender = profile.Gender,
            DateOfBirth = profile.DateOfBirth,
            Address = profile.Address,
            AvatarUrl = !string.IsNullOrWhiteSpace(profile.AvatarUrl)
                ? _cloudinaryService.BuildImageUrl(profile.AvatarUrl)
                : null
        });
    }

    public async Task<BaseResponse<BankAccountDto>> CreateBankAccountAsync(long currentUserId, string currentUserRefCode, CreateBankAccountRequestDto request)
    {
        var (bankError, accountNumber, accountHolderName) = NormalizeBankAccount(request.BankCode, request.AccountNumber, request.AccountHolderName);
        if (bankError != null)
            return BaseResponse<BankAccountDto>.Fail(bankError);
        request.AccountNumber = accountNumber;
        request.AccountHolderName = accountHolderName;

        var repoBank = _unitOfWork.GetRepository<BankAccount>();

        var activeCount = await repoBank.Query().CountAsync(x => x.AccountId == currentUserId && x.IsActive);
        if (activeCount >= MaxBankAccounts)
            return BaseResponse<BankAccountDto>.Fail($"Chỉ lưu được tối đa {MaxBankAccounts} tài khoản ngân hàng");

        if (await repoBank.Query().AnyAsync(x => x.AccountId == currentUserId && x.IsActive && x.BankCode == request.BankCode && x.AccountNumber == request.AccountNumber))
            return BaseResponse<BankAccountDto>.Fail("Tài khoản ngân hàng này đã được thêm");

        if (activeCount == 0)
            request.IsDefault = true;

        if (request.IsDefault)
        {
            var defaultBanks = await repoBank
                .Query()
                .Where(x =>
                    x.AccountId == currentUserId &&
                    x.IsDefault &&
                    x.IsActive)
                .ToListAsync();

            foreach (var item in defaultBanks)
            {
                item.IsDefault = false;
                item.UpdatedAt = DateTimeHelper.VnNow;
                item.UpdatedBy = currentUserId;

                repoBank.Update(item);
            }
        }

        var bankAccount = new BankAccount
        {
            RefCode = currentUserRefCode,
            AccountId = currentUserId,
            BankName = request.BankName,
            BankCode = request.BankCode,
            AccountNumber = request.AccountNumber,
            AccountHolderName = request.AccountHolderName,
            IsDefault = request.IsDefault,
            IsActive = true,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        };

        await repoBank.AddAsync(bankAccount);
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<BankAccountDto>.Success(new BankAccountDto
        {
            Id = bankAccount.Id,
            RefCode = bankAccount.RefCode,
            AccountId = bankAccount.AccountId,
            BankName = bankAccount.BankName,
            BankCode = bankAccount.BankCode,
            AccountNumber = bankAccount.AccountNumber,
            AccountHolderName = bankAccount.AccountHolderName,
            IsDefault = bankAccount.IsDefault,
            IsActive = bankAccount.IsActive
        });
    }

    public async Task<BaseResponse<BankAccountDto>> UpdateBankAccountAsync(long currentUserId, string currentUserRefCode, UpdateBankAccountRequestDto request)
    {
        var (bankError, accountNumber, accountHolderName) = NormalizeBankAccount(request.BankCode, request.AccountNumber, request.AccountHolderName);
        if (bankError != null)
            return BaseResponse<BankAccountDto>.Fail(bankError);
        request.AccountNumber = accountNumber;
        request.AccountHolderName = accountHolderName;

        var repoBank = _unitOfWork.GetRepository<BankAccount>();

        var bankAccount = await repoBank.FirstOrDefaultAsync(x =>
            x.Id == request.Id &&
            x.AccountId == currentUserId &&
            x.IsActive);

        if (bankAccount is null)
            return BaseResponse<BankAccountDto>.Fail("Không tìm thấy tài khoản ngân hàng");

        if (await repoBank.Query().AnyAsync(x => x.Id != bankAccount.Id && x.AccountId == currentUserId && x.IsActive && x.BankCode == request.BankCode && x.AccountNumber == request.AccountNumber))
            return BaseResponse<BankAccountDto>.Fail("Tài khoản ngân hàng này đã được thêm");

        if (bankAccount.IsDefault)
            request.IsDefault = true;

        if (request.IsDefault)
        {
            var defaultBanks = await repoBank
                .Query()
                .Where(x =>
                    x.AccountId == currentUserId &&
                    x.Id != bankAccount.Id &&
                    x.IsDefault &&
                    x.IsActive)
                .ToListAsync();

            foreach (var item in defaultBanks)
            {
                item.IsDefault = false;
                item.UpdatedAt = DateTimeHelper.VnNow;
                item.UpdatedBy = currentUserId;

                repoBank.Update(item);
            }
        }

        bankAccount.BankName = request.BankName;
        bankAccount.BankCode = request.BankCode;
        bankAccount.AccountNumber = request.AccountNumber;
        bankAccount.AccountHolderName = request.AccountHolderName;
        bankAccount.IsDefault = request.IsDefault;
        bankAccount.UpdatedAt = DateTimeHelper.VnNow;
        bankAccount.UpdatedBy = currentUserId;

        repoBank.Update(bankAccount);
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<BankAccountDto>.Success(new BankAccountDto
        {
            Id = bankAccount.Id,
            RefCode = bankAccount.RefCode,
            AccountId = bankAccount.AccountId,
            BankName = bankAccount.BankName,
            BankCode = bankAccount.BankCode,
            AccountNumber = bankAccount.AccountNumber,
            AccountHolderName = bankAccount.AccountHolderName,
            IsDefault = bankAccount.IsDefault,
            IsActive = bankAccount.IsActive
        });
    }

    public async Task<BaseResponse<string>> DeleteBankAccountAsync(long currentUserId, long id)
    {
        var repoBank = _unitOfWork.GetRepository<BankAccount>();

        var bankAccount = await repoBank.FirstOrDefaultAsync(x => x.Id == id && x.AccountId == currentUserId && x.IsActive);
        if (bankAccount is null)
            return BaseResponse<string>.Fail("Không tìm thấy tài khoản ngân hàng");

        var others = await repoBank.Query()
            .Where(x => x.AccountId == currentUserId && x.IsActive && x.Id != id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        if (others.Count == 0 && await _unitOfWork.GetRepository<Store>().Query().AnyAsync(x => x.OwnerAccountId == currentUserId && !x.IsDeleted && x.AllowBankTransfer))
            return BaseResponse<string>.Fail("Cửa hàng đang bật chuyển khoản. Hãy tắt chuyển khoản hoặc thêm tài khoản khác trước khi xoá");

        var now = DateTimeHelper.VnNow;

        bankAccount.IsActive = false;
        bankAccount.IsDefault = false;
        bankAccount.UpdatedAt = now;
        bankAccount.UpdatedBy = currentUserId;
        repoBank.Update(bankAccount);

        if (others.Count > 0 && !others.Any(x => x.IsDefault))
        {
            others[0].IsDefault = true;
            others[0].UpdatedAt = now;
            others[0].UpdatedBy = currentUserId;
            repoBank.Update(others[0]);
        }

        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<string>.Success("Đã xoá tài khoản ngân hàng");
    }

    private static (string? Error, string AccountNumber, string AccountHolderName) NormalizeBankAccount(string? bankCode, string? accountNumber, string? accountHolderName)
    {
        var number = System.Text.RegularExpressions.Regex.Replace(accountNumber ?? "", @"\s", "");
        var holder = new string((accountHolderName ?? "").Replace('đ', 'd').Replace('Đ', 'D')
            .Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray()).ToUpperInvariant();
        holder = System.Text.RegularExpressions.Regex.Replace(holder, @"\s+", " ").Trim();

        string? error = null;
        if (string.IsNullOrWhiteSpace(bankCode))
            error = "Vui lòng chọn ngân hàng";
        else if (!System.Text.RegularExpressions.Regex.IsMatch(number, @"^\d{6,19}$"))
            error = "Số tài khoản gồm 6–19 chữ số";
        else if (!System.Text.RegularExpressions.Regex.IsMatch(holder, @"^[A-Z ]{2,100}$"))
            error = "Tên chủ tài khoản chỉ gồm chữ in hoa không dấu";

        return (error, number, holder);
    }

    private static string? NormalizePhone(string? phone)
        => string.IsNullOrWhiteSpace(phone) ? null : System.Text.RegularExpressions.Regex.Replace(phone, @"[\s.\-]", "");

    private static string? ValidateProfile(string? fullName, string? phone, string? gender, DateOnly? dateOfBirth, string? address)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "Vui lòng nhập họ tên";
        if (fullName.Trim().Length > 100)
            return "Họ tên tối đa 100 ký tự";

        var normalizedPhone = NormalizePhone(phone);
        if (normalizedPhone != null && !VnPhoneRegex.IsMatch(normalizedPhone))
            return "Số điện thoại không hợp lệ";

        if (!string.IsNullOrWhiteSpace(gender) && !Genders.Contains(gender.Trim()))
            return "Giới tính chỉ được là Nam, Nữ hoặc Khác";

        if (dateOfBirth != null && (dateOfBirth > DateOnly.FromDateTime(DateTimeHelper.VnNow) || dateOfBirth < new DateOnly(1900, 1, 1)))
            return "Ngày sinh không hợp lệ";

        if (address?.Trim().Length > 255)
            return "Địa chỉ tối đa 255 ký tự";

        return null;
    }
}
