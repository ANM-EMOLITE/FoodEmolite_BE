using P = FoodEmolite.Application.Permissions.Permission;

namespace FoodEmolite.Application.Permissions;

public class PermissionGroup
{
    public string Name { get; init; } = string.Empty;
    public List<PermissionFeature> Features { get; init; } = [];
}

public class PermissionFeature
{
    public string Name { get; init; } = string.Empty;
    public List<PermissionItem> Permissions { get; init; } = [];
}

public class PermissionItem
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    /// <summary>Các quyền phải có trước khi dùng được quyền này.</summary>
    public string[] Requires { get; init; } = [];
}

/// <summary>Cây quyền cố định: nhóm → chức năng → từng quyền. FE lấy cây này qua API để vẽ trang phân quyền.</summary>
public static class PermissionCatalog
{
    public static readonly IReadOnlyList<PermissionGroup> Groups =
    [
        Group("Tổng quan", Feature("Tổng quan", Item(P.DashboardView, "Xem tổng quan"))),
        Group("Bán hàng",
            Feature("Đơn hàng",
                Item(P.OrderView, "Xem danh sách đơn hàng"),
                Item(P.OrderDetail, "Xem chi tiết đơn hàng", P.OrderView),
                Item(P.OrderConfirmPayment, "Xác nhận thanh toán", P.OrderView),
                Item(P.OrderPrice, "Chốt giá ghi nợ", P.OrderView, P.OrderDetail),
                Item(P.OrderCancel, "Huỷ đơn hàng", P.OrderView, P.OrderDetail),
                Item(P.OrderPrint, "In và tải hoá đơn", P.OrderView),
                Item(P.OrderExport, "Xuất Excel đơn hàng", P.OrderView)),
            Feature("POS bán hàng", Item(P.PosSell, "Bán hàng tại quầy")),
            Feature("Khuyến mãi",
                Item(P.PromotionView, "Xem danh sách khuyến mãi"),
                Item(P.PromotionDetail, "Xem chi tiết khuyến mãi", P.PromotionView),
                Item(P.PromotionCreate, "Thêm khuyến mãi", P.PromotionView),
                Item(P.PromotionUpdate, "Sửa khuyến mãi", P.PromotionView, P.PromotionDetail),
                Item(P.PromotionDelete, "Xoá khuyến mãi", P.PromotionView),
                Item(P.PromotionPause, "Tạm dừng, chạy lại khuyến mãi", P.PromotionView, P.PromotionDetail),
                Item(P.PromotionCancel, "Huỷ khuyến mãi", P.PromotionView, P.PromotionDetail)),
            Feature("Đánh giá", Item(P.ReviewView, "Xem đánh giá"))),
        Group("Hàng hoá",
            Feature("Sản phẩm",
                Item(P.ProductView, "Xem danh sách sản phẩm"),
                Item(P.ProductDetail, "Xem chi tiết sản phẩm", P.ProductView),
                Item(P.ProductCreate, "Thêm sản phẩm", P.ProductView),
                Item(P.ProductUpdate, "Sửa sản phẩm", P.ProductView, P.ProductDetail),
                Item(P.ProductDelete, "Xoá sản phẩm", P.ProductView),
                Item(P.ProductToggle, "Ẩn, hiện sản phẩm", P.ProductView),
                Item(P.ProductExport, "Xuất Excel sản phẩm", P.ProductView)),
            Feature("Danh mục",
                Item(P.CategoryView, "Xem danh sách danh mục"),
                Item(P.CategoryCreate, "Thêm danh mục", P.CategoryView),
                Item(P.CategoryUpdate, "Sửa danh mục", P.CategoryView),
                Item(P.CategoryDelete, "Xoá danh mục", P.CategoryView))),
        Group("Quản lý kho",
            Feature("Tồn kho",
                Item(P.StockView, "Xem danh sách tồn kho"),
                Item(P.StockExport, "Xuất Excel tồn kho", P.StockView)),
            Feature("Nhập kho",
                Item(P.ReceiptView, "Xem danh sách phiếu nhập"),
                Item(P.ReceiptDetail, "Xem chi tiết phiếu nhập", P.ReceiptView),
                Item(P.ReceiptCreate, "Thêm phiếu nhập", P.ReceiptView)),
            Feature("Kiểm kho",
                Item(P.StocktakeView, "Xem danh sách phiếu kiểm"),
                Item(P.StocktakeDetail, "Xem chi tiết phiếu kiểm", P.StocktakeView),
                Item(P.StocktakeCreate, "Thêm phiếu kiểm", P.StocktakeView))),
        Group("Đối tác",
            Feature("Khách hàng",
                Item(P.CustomerView, "Xem danh sách khách hàng"),
                Item(P.CustomerDetail, "Xem chi tiết khách hàng", P.CustomerView),
                Item(P.CustomerChargeWallet, "Trừ tiền ví khách", P.CustomerView, P.CustomerDetail),
                Item(P.CustomerExport, "Xuất Excel khách hàng", P.CustomerView)),
            Feature("Nhà cung cấp",
                Item(P.SupplierView, "Xem danh sách nhà cung cấp"),
                Item(P.SupplierDetail, "Xem chi tiết nhà cung cấp", P.SupplierView),
                Item(P.SupplierCreate, "Thêm nhà cung cấp", P.SupplierView),
                Item(P.SupplierUpdate, "Sửa nhà cung cấp", P.SupplierView, P.SupplierDetail),
                Item(P.SupplierDelete, "Xoá nhà cung cấp", P.SupplierView))),
        Group("Nhân sự",
            Feature("Nhân viên",
                Item(P.StaffView, "Xem danh sách nhân viên"),
                Item(P.StaffDetail, "Xem chi tiết nhân viên", P.StaffView),
                Item(P.StaffCreate, "Thêm nhân viên", P.StaffView),
                Item(P.StaffUpdate, "Sửa nhân viên", P.StaffView, P.StaffDetail),
                Item(P.StaffDelete, "Xoá nhân viên", P.StaffView)),
            Feature("Phân quyền",
                Item(P.RoleView, "Xem danh sách vai trò"),
                Item(P.RoleDetail, "Xem chi tiết vai trò", P.RoleView),
                Item(P.RoleCreate, "Thêm vai trò", P.RoleView),
                Item(P.RoleUpdate, "Sửa vai trò", P.RoleView, P.RoleDetail),
                Item(P.RoleDelete, "Xoá vai trò", P.RoleView))),
        Group("Tài chính",
            Feature("Ghi nợ",
                Item(P.DebtView, "Xem danh sách ghi nợ"),
                Item(P.DebtResolve, "Xử lý ghi nợ", P.DebtView),
                Item(P.DebtExport, "Xuất Excel ghi nợ", P.DebtView)),
            Feature("Phiếu thu chi",
                Item(P.VoucherView, "Xem danh sách phiếu"),
                Item(P.VoucherCreate, "Thêm phiếu", P.VoucherView),
                Item(P.VoucherCancel, "Huỷ phiếu", P.VoucherView),
                Item(P.VoucherExport, "Xuất Excel phiếu", P.VoucherView)),
            Feature("Giao dịch ngân hàng",
                Item(P.BankView, "Xem danh sách giao dịch"),
                Item(P.BankSync, "Đồng bộ giao dịch", P.BankView),
                Item(P.BankHandle, "Đánh dấu đã xử lý", P.BankView)),
            Feature("Số dư quyết toán", Item(P.BalanceView, "Xem số dư quyết toán"))),
        Group("Báo cáo",
            Feature("Thống kê",
                Item(P.RevenueView, "Xem thống kê"),
                Item(P.RevenueExport, "Xuất báo cáo Excel, PDF", P.RevenueView)),
            Feature("Báo cáo đơn hàng", Item(P.OrderReportView, "Xem báo cáo đơn hàng"))),
        Group("Hệ thống",
            Feature("Thông báo", Item(P.NotificationView, "Xem thông báo")),
            Feature("Lịch sử hoạt động", Item(P.ActivityView, "Xem lịch sử hoạt động"))),
        Group("Cài đặt",
            Feature("Phương thức thanh toán",
                Item(P.PaymentMethodView, "Xem phương thức thanh toán"),
                Item(P.PaymentMethodUpdate, "Sửa phương thức thanh toán", P.PaymentMethodView)),
            Feature("Tích điểm",
                Item(P.LoyaltyView, "Xem danh sách quà đổi điểm"),
                Item(P.LoyaltyCreate, "Thêm quà đổi điểm", P.LoyaltyView),
                Item(P.LoyaltyUpdate, "Sửa quà đổi điểm", P.LoyaltyView),
                Item(P.LoyaltyDelete, "Xoá quà đổi điểm", P.LoyaltyView),
                Item(P.LoyaltySetting, "Sửa cài đặt tích điểm", P.LoyaltyView)),
            Feature("Link đặt món",
                Item(P.OrderLinkView, "Xem danh sách link"),
                Item(P.OrderLinkCreate, "Thêm link", P.OrderLinkView),
                Item(P.OrderLinkPause, "Tạm dừng, mở lại link", P.OrderLinkView),
                Item(P.OrderLinkExtend, "Gia hạn link", P.OrderLinkView),
                Item(P.OrderLinkEnd, "Kết thúc link", P.OrderLinkView)))
    ];

    private static readonly Dictionary<string, PermissionItem> Items = Groups
        .SelectMany(x => x.Features)
        .SelectMany(x => x.Permissions)
        .ToDictionary(x => x.Code);

    public static IReadOnlyCollection<string> All => Items.Keys;

    /// <summary>Bỏ mã lạ/trùng, thêm các quyền bắt buộc đi kèm, xếp theo thứ tự của cây quyền.</summary>
    public static List<string> Normalize(IEnumerable<string>? codes)
    {
        var selected = (codes ?? []).Where(Items.ContainsKey).ToHashSet();

        foreach (var code in selected.ToList())
            selected.UnionWith(Items[code].Requires);

        return Items.Keys.Where(selected.Contains).ToList();
    }

    private static PermissionGroup Group(string name, params PermissionFeature[] features) => new() { Name = name, Features = [.. features] };

    private static PermissionFeature Feature(string name, params PermissionItem[] items) => new() { Name = name, Permissions = [.. items] };

    private static PermissionItem Item(string code, string name, params string[] requires) => new() { Code = code, Name = name, Requires = requires };
}

/// <summary>Các vai trò cố định mỗi cửa hàng luôn có sẵn.</summary>
public static class FixedRoles
{
    public static readonly IReadOnlyList<(string Code, string Name, string Description, string[] Permissions)> All =
    [
        ("CASHIER", "Thu ngân", "Bán hàng, nhận đơn và thu tiền",
        [
            P.OrderView, P.OrderDetail, P.OrderConfirmPayment, P.OrderPrice, P.OrderPrint, P.PosSell, P.ProductView,
            P.CustomerView, P.CustomerDetail, P.VoucherView, P.VoucherCreate, P.NotificationView
        ]),
        ("STOCK_KEEPER", "Thủ kho", "Nhập kho, kiểm kho và nhà cung cấp",
        [
            P.ProductView, P.CategoryView, P.StockView, P.StockExport, P.ReceiptView, P.ReceiptDetail, P.ReceiptCreate,
            P.StocktakeView, P.StocktakeDetail, P.StocktakeCreate,
            P.SupplierView, P.SupplierDetail, P.SupplierCreate, P.SupplierUpdate, P.SupplierDelete
        ])
    ];
}
