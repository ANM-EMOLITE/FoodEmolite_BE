namespace FoodEmolite.API.Filters;

/// <summary>
/// Nhân viên cần ít nhất một trong các quyền này. AgentValidationFilter đọc attribute này để kiểm tra;
/// API có AgentValidation mà không gắn RequirePermission thì chỉ chủ cửa hàng gọi được.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class RequirePermissionAttribute : Attribute
{
    public RequirePermissionAttribute(params string[] codes)
    {
        Codes = codes;
    }

    public string[] Codes { get; }
}
