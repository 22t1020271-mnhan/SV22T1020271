using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SV22T1020271.Shop.Models
{
    public class Category
    {
        [Key] // Đánh dấu đây là khóa chính
        [Column("CategoryID")] // Ép map đúng vào cột CategoryID trong CSDL
        public int CategoryID { get; set; } // Đổi Id thành CategoryID

        public string CategoryName { get; set; }

        // Lưu ý: Nếu trong CSDL bảng Categories của bạn có thêm cột Description (Mô tả), 
        // bạn cũng cần khai báo thêm vào đây nhé. Ví dụ:
        // public string Description { get; set; }
    }
}