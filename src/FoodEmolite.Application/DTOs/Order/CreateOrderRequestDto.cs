namespace FoodEmolite.Application.DTOs.Order
{
    public class CreateOrderRequestDto
    {
        public string StoreRefCode { get; set; }

        // Mã link đặt món (store_order_links.code) nếu khách vào từ link — link phải còn hoạt động mới đặt được.
        public string? OrderLinkCode { get; set; }

        public string? Note { get; set; }

        public List<CreateOrderItemRequestDto> Items { get; set; } = new();

        public List<SelectedGiftRequestDto> SelectedGifts { get; set; } = new();

        // Món khách chọn để nhận giảm giá cho các promotion PRODUCT_DISCOUNT dạng
        // "áp dụng toàn bộ sản phẩm" (ApplyToAllProducts = true) — mỗi promotion chọn 1 món.
        public List<SelectedStoreWideDiscountRequestDto> SelectedStoreWideDiscounts { get; set; } = new();

        // Mã khuyến mãi khách nhập (không bắt buộc) — chỉ những promotion có promotion_code
        // mới cần mã này để được áp dụng; promotion không có mã sẽ tự áp dụng như bình thường.
        public string? PromoCode { get; set; }

        public long? LoyaltyVoucherId { get; set; }

        // CASH | BANK_TRANSFER — mặc định chuyển khoản (giữ hành vi cũ nếu FE không gửi)
        public string PaymentMethod { get; set; } = "BANK_TRANSFER";

        // Địa chỉ giao hàng — chỉ dùng cho đơn giao hàng (user / khách vãng lai), bỏ qua với đơn tại quầy (POS).
        // Tất cả không bắt buộc (khách nhập ở trang "Thông tin nhận hàng"). Nguồn đơn / loại đơn do BE tự xác định.
        // Tỉnh/Phường lấy từ danh mục open-source provinces.open-api.vn (FE gọi trực tiếp) nên gửi kèm cả mã và tên.
        public string? DeliveryPhone { get; set; }

        public string? DeliveryProvinceCode { get; set; }

        public string? DeliveryProvinceName { get; set; }

        public string? DeliveryWardCode { get; set; }

        public string? DeliveryWardName { get; set; }

        // Số nhà, tên đường
        public string? DeliveryStreet { get; set; }

        // Tọa độ lấy từ "Dùng vị trí hiện tại" trên trình duyệt (không bắt buộc)
        public decimal? DeliveryLatitude { get; set; }

        public decimal? DeliveryLongitude { get; set; }
    }

    public class SelectedGiftRequestDto
    {
        public long PromotionId { get; set; }

        public long StoreFoodId { get; set; }
    }

    public class SelectedStoreWideDiscountRequestDto
    {
        public long PromotionId { get; set; }

        public long StoreFoodId { get; set; }
    }

    public class CreateOrderItemRequestDto
    {
        public long StoreFoodId { get; set; }

        public int Quantity { get; set; }

        public string? Note { get; set; }

        public List<CreateOrderItemOptionRequestDto> Options { get; set; } = new();
    }

    public class CreateOrderItemOptionRequestDto
    {
        public long OptionGroupId { get; set; }

        public string OptionGroupName { get; set; }

        public long OptionId { get; set; }

        public string OptionName { get; set; }

        public decimal AdditionalPrice { get; set; }
    }
}