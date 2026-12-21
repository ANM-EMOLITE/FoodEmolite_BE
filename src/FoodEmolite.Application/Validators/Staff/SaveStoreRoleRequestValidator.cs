using FluentValidation;
using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Application.Permissions;

namespace FoodEmolite.Application.Validators.Staff;

public class SaveStoreRoleRequestValidator : AbstractValidator<SaveStoreRoleRequestDto>
{
    public SaveStoreRoleRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.RoleName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên vai trò");
        RuleFor(x => x.RoleName).Must(name => name.Trim().Length <= 100).WithMessage("Tên vai trò tối đa 100 ký tự");
        RuleFor(x => x.Description).Must(text => text is null || text.Trim().Length <= 255).WithMessage("Mô tả tối đa 255 ký tự");
        RuleFor(x => x.Permissions).Must(codes => PermissionCatalog.Normalize(codes).Count > 0).WithMessage("Vui lòng chọn ít nhất một quyền");
    }
}
