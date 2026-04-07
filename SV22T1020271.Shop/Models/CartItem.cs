namespace SV22T1020271.Shop.Models
{
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public string Photo { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        // Thành tiền của một món hàng
        public decimal TotalPrice => Quantity * UnitPrice;
    }
}