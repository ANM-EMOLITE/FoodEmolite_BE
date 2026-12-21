using FoodEmolite.Shared.Common;
using FoodEmolite.Application.DTOs.Auth;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace FoodEmolite.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IActivityLogService _activityLogService;

    public AuthService(
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor,
        IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
        _activityLogService = activityLogService;
    }

    public async Task<BaseResponse<string>> RegisterAsync(RegisterRequest request)
    {
        var repoAccount =
            _unitOfWork.GetRepository<Account>();

        var existedEmail = await repoAccount.AnyAsync(x => x.Email == request.Email);

        if (existedEmail)
        {
            return BaseResponse<string>.Fail("Email đã được sử dụng");
        }

        var existedUsername = await repoAccount
            .AnyAsync(x =>
                x.Username == request.Username);

        if (existedUsername)
        {
            return BaseResponse<string>.Fail("Tên đăng nhập đã tồn tại");
        }

        var account = new Account
        {
            RefCode = Guid.NewGuid().ToString().ToUpper(),
            Username = request.Username,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "User"
        };

        await repoAccount.AddAsync(account);
        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<string>.Success("Đăng ký thành công");
    }
    public async Task<BaseResponse<LoginResponse>> LoginAsync(LoginRequest request)
    {
        var repoAccount = _unitOfWork.GetRepository<Account>();

        var account = await repoAccount
            .FirstOrDefaultAsync(x =>
                x.Email == request.Input ||
                x.Username == request.Input);

        if (account is null)
        {
            return BaseResponse<LoginResponse>
                .Fail("Tài khoản không tồn tại");
        }

        var isValid = BCrypt.Net.BCrypt
            .Verify(
                request.Password,
                account.PasswordHash);

        if (!isValid)
        {
            return BaseResponse<LoginResponse>
                .Fail("Mật khẩu không đúng");
        }

        if (!account.IsActive || account.IsDeleted)
            return BaseResponse<LoginResponse>.Fail("Tài khoản đã bị khoá hoặc không còn sử dụng");

        return await CreateLoginResponseAsync(account);
    }
    public async Task<BaseResponse<LoginResponse>> DeviceLoginAsync(DeviceLoginRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.DeviceId) || string.IsNullOrWhiteSpace(request.DeviceSecret))
            return BaseResponse<LoginResponse>.Fail("Thiết bị chưa liên kết với tài khoản nào");

        var secretHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.DeviceSecret)));

        var account = await (
                from c in _unitOfWork.GetRepository<Customer>().Query()
                join a in _unitOfWork.GetRepository<Account>().Query() on c.LinkedAccountId equals a.Id
                where c.DeviceId == request.DeviceId && c.DeviceSecretHash == secretHash && a.IsActive && !a.IsDeleted
                select a)
            .FirstOrDefaultAsync();

        return account is null
            ? BaseResponse<LoginResponse>.Fail("Thiết bị chưa liên kết với tài khoản nào")
            : await CreateLoginResponseAsync(account);
    }
    private async Task<BaseResponse<LoginResponse>> CreateLoginResponseAsync(Account account)
    {
        var repoSession = _unitOfWork.GetRepository<UserSession>();
        var httpContext = _httpContextAccessor.HttpContext;

        var userAgent = httpContext?
            .Request
            .Headers["User-Agent"]
            .ToString();

        var deviceName = userAgent;
        var now = DateTimeHelper.VnNow;
        var refreshToken = Guid.NewGuid().ToString();
        var existingSession = await repoSession
            .FirstOrDefaultAsync(x =>
                x.AccountId == account.Id &&
                x.UserAgent == userAgent &&
                x.ExpiredAt > now &&
                !x.IsDeleted);

        if (existingSession is null)
        {
            var newSession = new UserSession
            {
                AccountId = account.Id,
                RefreshToken = refreshToken,
                UserAgent = userAgent,
                DeviceName = deviceName,
                IsVerified = false,
                LastAccessAt = now,
                ExpiredAt = now.AddDays(30),
                IsActived = true,
                IsDeleted = false,
                CreatedAt = now,
                CreatedBy = account.Id
            };

            await repoSession.AddAsync(newSession);
        }
        else
        {
            existingSession.LastAccessAt = now;
            existingSession.UpdatedAt = now;
            existingSession.UpdatedBy = account.Id;

            repoSession.Update(existingSession);
        }

        await _unitOfWork.SaveChangesAsync();

        return BaseResponse<LoginResponse>
            .Success(new LoginResponse
            {
                Token = JwtHelper.GenerateToken(
                    account,
                    _configuration),

                ExpiredAt = JwtHelper
                    .GetExpiredTime(_configuration)
            });
    }
    public async Task<BaseResponse<string>> ChangePasswordAsync(long userId, ChangePasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            return BaseResponse<string>.Fail("Mật khẩu mới phải có ít nhất 6 ký tự");

        if (request.NewPassword != request.ConfirmNewPassword)
            return BaseResponse<string>.Fail("Xác nhận mật khẩu mới không khớp");

        var repoAccount = _unitOfWork.GetRepository<Account>();

        var account = await repoAccount.FirstOrDefaultAsync(x => x.Id == userId && !x.IsDeleted);

        if (account is null)
            return BaseResponse<string>.Fail("Tài khoản không tồn tại");

        if (!BCrypt.Net.BCrypt.Verify(request.OldPassword, account.PasswordHash))
            return BaseResponse<string>.Fail("Mật khẩu hiện tại không đúng");

        account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        account.UpdatedAt = DateTimeHelper.VnNow;
        account.UpdatedBy = userId;

        repoAccount.Update(account);
        await _unitOfWork.SaveChangesAsync();

        await _unitOfWork.GetRepository<Customer>().Query()
            .Where(x => x.LinkedAccountId == userId && x.DeviceSecretHash != null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DeviceSecretHash, (string?)null));

        return BaseResponse<string>.Success("Đổi mật khẩu thành công");
    }
    public async Task<BaseResponse<bool>> CheckEmailAsync(string email)
    {
        var repoAccount =_unitOfWork.GetRepository<Account>();
        var existed = await repoAccount.AnyAsync(x => x.Email == email);

        return BaseResponse<bool>.Success(existed);
    }
    public async Task<BaseResponse<CurrentUserResponse>> VerifyAsync(long userId)
    {
        var repoAccount = _unitOfWork.GetRepository<Account>();

        var account = await repoAccount
            .FirstOrDefaultAsync(x => x.Id == userId && x.IsActive && !x.IsDeleted);

        if (account is null)
            return BaseResponse<CurrentUserResponse>
                .Fail("Tài khoản không tồn tại");

        var access = await _unitOfWork.GetStoreAccessAsync(userId);

        return BaseResponse<CurrentUserResponse>
            .Success(new CurrentUserResponse
            {
                Id = account.Id,
                RefCode = account.RefCode,
                Username = account.Username,
                Email = account.Email,
                Role = account.Role,
                IsStoreOwner = access?.IsOwner ?? false,
                StoreRoleName = access?.RoleName,
                Permissions = access?.Permissions ?? []
            });
    }
}