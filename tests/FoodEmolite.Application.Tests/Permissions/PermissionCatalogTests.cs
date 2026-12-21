using FoodEmolite.Application.Permissions;
using Xunit;

namespace FoodEmolite.Application.Tests.Permissions;

public class PermissionCatalogTests
{
    private static readonly List<PermissionItem> Items = PermissionCatalog.Groups
        .SelectMany(group => group.Features)
        .SelectMany(feature => feature.Permissions)
        .ToList();

    [Fact]
    public void Codes_are_unique_and_required_codes_exist()
    {
        var codes = Items.Select(x => x.Code).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(Items.SelectMany(x => x.Requires), code => Assert.Contains(code, codes));
    }

    [Fact]
    public void Every_permission_constant_is_in_the_catalog()
    {
        var constants = typeof(Permission).GetFields().Where(x => x.IsLiteral).Select(x => (string)x.GetRawConstantValue()!);

        Assert.Equal(constants.Order(), PermissionCatalog.All.Order());
    }

    [Fact]
    public void Normalize_adds_required_permissions_and_drops_unknown_codes()
    {
        var result = PermissionCatalog.Normalize([Permission.StaffUpdate, "unknown"]);

        Assert.Equal(new[] { Permission.StaffView, Permission.StaffDetail, Permission.StaffUpdate }.Order(), result.Order());
    }

    [Fact]
    public void Fixed_roles_only_use_known_permissions_with_their_requirements()
    {
        Assert.All(FixedRoles.All, role => Assert.Equal(role.Permissions.Order(), PermissionCatalog.Normalize(role.Permissions).Order()));
    }
}
