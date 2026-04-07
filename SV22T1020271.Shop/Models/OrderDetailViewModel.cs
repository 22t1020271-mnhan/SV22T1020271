namespace SV22T1020271.Shop.Models
{
    public class OrderDetailViewModel
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public string Photo { get; set; }
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }
        public decimal Total => Quantity * SalePrice;
    }
}