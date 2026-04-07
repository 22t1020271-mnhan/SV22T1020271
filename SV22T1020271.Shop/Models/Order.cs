using System.ComponentModel.DataAnnotations;
namespace SV22T1020271.Shop.Models
{
    public class Order
    {
        [Key]
        public int OrderID { get; set; }
        public int CustomerID { get; set; }
        public DateTime OrderTime { get; set; }
        public DateTime? AcceptTime { get; set; }
        public string DeliveryProvince { get; set; }
        public string DeliveryAddress { get; set; }
        public int Status { get; set; } // 1: Chờ duyệt, 2: Đã duyệt...
    }
}