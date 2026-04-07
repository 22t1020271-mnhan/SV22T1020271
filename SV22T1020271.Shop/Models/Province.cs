using System.ComponentModel.DataAnnotations;

namespace SV22T1020271.Shop.Models
{
    public class Province
    {
        [Key] // Bắt buộc phải có để tránh lỗi "requires a primary key"
        public string ProvinceName { get; set; }
    }
}