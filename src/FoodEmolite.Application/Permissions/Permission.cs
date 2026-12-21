namespace FoodEmolite.Application.Permissions;

/// <summary>Mã quyền cố định của hệ thống. Vai trò lưu các mã này, FE dùng cùng mã để ẩn/hiện nút.</summary>
public static class Permission
{
    public const string DashboardView = "dashboard.view";

    public const string OrderView = "order.view";
    public const string OrderDetail = "order.detail";
    public const string OrderConfirmPayment = "order.confirm-payment";
    public const string OrderPrice = "order.price";
    public const string OrderCancel = "order.cancel";
    public const string OrderPrint = "order.print";
    public const string OrderExport = "order.export";

    public const string PosSell = "pos.sell";

    public const string PromotionView = "promotion.view";
    public const string PromotionDetail = "promotion.detail";
    public const string PromotionCreate = "promotion.create";
    public const string PromotionUpdate = "promotion.update";
    public const string PromotionDelete = "promotion.delete";
    public const string PromotionPause = "promotion.pause";
    public const string PromotionCancel = "promotion.cancel";

    public const string ReviewView = "review.view";

    public const string ProductView = "product.view";
    public const string ProductDetail = "product.detail";
    public const string ProductCreate = "product.create";
    public const string ProductUpdate = "product.update";
    public const string ProductDelete = "product.delete";
    public const string ProductToggle = "product.toggle";
    public const string ProductExport = "product.export";

    public const string CategoryView = "category.view";
    public const string CategoryCreate = "category.create";
    public const string CategoryUpdate = "category.update";
    public const string CategoryDelete = "category.delete";

    public const string StockView = "stock.view";
    public const string StockExport = "stock.export";

    public const string ReceiptView = "receipt.view";
    public const string ReceiptDetail = "receipt.detail";
    public const string ReceiptCreate = "receipt.create";

    public const string StocktakeView = "stocktake.view";
    public const string StocktakeDetail = "stocktake.detail";
    public const string StocktakeCreate = "stocktake.create";

    public const string CustomerView = "customer.view";
    public const string CustomerDetail = "customer.detail";
    public const string CustomerChargeWallet = "customer.charge-wallet";
    public const string CustomerExport = "customer.export";

    public const string SupplierView = "supplier.view";
    public const string SupplierDetail = "supplier.detail";
    public const string SupplierCreate = "supplier.create";
    public const string SupplierUpdate = "supplier.update";
    public const string SupplierDelete = "supplier.delete";

    public const string StaffView = "staff.view";
    public const string StaffDetail = "staff.detail";
    public const string StaffCreate = "staff.create";
    public const string StaffUpdate = "staff.update";
    public const string StaffDelete = "staff.delete";

    public const string RoleView = "role.view";
    public const string RoleDetail = "role.detail";
    public const string RoleCreate = "role.create";
    public const string RoleUpdate = "role.update";
    public const string RoleDelete = "role.delete";

    public const string DebtView = "debt.view";
    public const string DebtResolve = "debt.resolve";
    public const string DebtExport = "debt.export";

    public const string VoucherView = "voucher.view";
    public const string VoucherCreate = "voucher.create";
    public const string VoucherCancel = "voucher.cancel";
    public const string VoucherExport = "voucher.export";

    public const string BankView = "bank.view";
    public const string BankSync = "bank.sync";
    public const string BankHandle = "bank.handle";

    public const string BalanceView = "balance.view";

    public const string RevenueView = "revenue.view";
    public const string RevenueExport = "revenue.export";

    public const string OrderReportView = "order-report.view";

    public const string NotificationView = "notification.view";
    public const string ActivityView = "activity.view";

    public const string PaymentMethodView = "payment-method.view";
    public const string PaymentMethodUpdate = "payment-method.update";

    public const string LoyaltyView = "loyalty.view";
    public const string LoyaltyCreate = "loyalty.create";
    public const string LoyaltyUpdate = "loyalty.update";
    public const string LoyaltyDelete = "loyalty.delete";
    public const string LoyaltySetting = "loyalty.setting";

    public const string OrderLinkView = "order-link.view";
    public const string OrderLinkCreate = "order-link.create";
    public const string OrderLinkPause = "order-link.pause";
    public const string OrderLinkExtend = "order-link.extend";
    public const string OrderLinkEnd = "order-link.end";
}
