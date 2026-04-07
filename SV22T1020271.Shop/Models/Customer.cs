namespace SV22T1020271.Shop.Models
{
    public class Customer
    {
        public int CustomerID { get; set; }
        public string CustomerName { get; set; }
        public string? ContactName { get; set; } // Thêm dấu ? để không bị báo "Required"
        public string? Province { get; set; }    // Thêm dấu ?
        public string? Address { get; set; }     // Thêm dấu ?
        public string? Phone { get; set; }       // Thêm dấu ?
        public string Email { get; set; }
        public string Password { get; set; }
        public bool IsLocked { get; set; }
    }
}