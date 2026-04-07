using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SV22T1020271.Shop.Models;
using System.Linq;
using Microsoft.Data.SqlClient;
using Dapper;

namespace SV22T1020271.Shop.Controllers
{
    public class AccountController : Controller
    {
        private readonly string _connectionString;

        // Tiêm IConfiguration để lấy chuỗi kết nối từ appsettings.json
        public AccountController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LiteCommerceDB");
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            // Dùng Dapper để truy vấn tìm khách hàng
            string sql = "SELECT * FROM Customers WHERE Email = @Email AND Password = @Password";
            var user = connection.QueryFirstOrDefault<Customer>(sql, new { Email = email, Password = password });

            if (user != null)
            {
                HttpContext.Session.SetString("CustomerId", user.CustomerID.ToString());
                HttpContext.Session.SetString("CustomerName", user.CustomerName);
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác.");
            return View();
        }

        [HttpGet]
        public IActionResult Register()
        {
            using var connection = new SqlConnection(_connectionString);
            // Lấy danh sách tỉnh thành bằng Dapper
            string sql = "SELECT * FROM Provinces ORDER BY ProvinceName";
            ViewBag.Provinces = connection.Query<Province>(sql).ToList();

            return View();
        }

        // ĐÃ SỬA: Nhận thêm biến confirmPassword từ form gửi lên
        [HttpPost]
        public IActionResult Register(Customer model, string confirmPassword)
        {
            using var connection = new SqlConnection(_connectionString);

            // 1. KIỂM TRA ĐỊA CHỈ PHẢI ĐƯỢC NHẬP
            if (string.IsNullOrWhiteSpace(model.Address))
            {
                ModelState.AddModelError("Address", "Vui lòng nhập số nhà, tên đường.");
            }

            // 2. KIỂM TRA 2 MẬT KHẨU PHẢI GIỐNG NHAU
            if (model.Password != confirmPassword)
            {
                ModelState.AddModelError("", "Lỗi: Xác nhận mật khẩu không khớp.");
            }

            if (ModelState.IsValid)
            {
                // Kiểm tra Email đã tồn tại chưa
                string checkSql = "SELECT COUNT(1) FROM Customers WHERE Email = @Email";
                int count = connection.ExecuteScalar<int>(checkSql, new { Email = model.Email });

                if (count > 0)
                {
                    ModelState.AddModelError("Email", "Email này đã được đăng ký.");
                    ViewBag.Provinces = connection.Query<Province>("SELECT * FROM Provinces ORDER BY ProvinceName").ToList();
                    return View(model);
                }

                // Gán giá trị mặc định
                model.ContactName = model.CustomerName;
                model.IsLocked = false;

                // Thêm mới bằng Dapper
                string insertSql = @"
                    INSERT INTO Customers (CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
                    VALUES (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @Password, @IsLocked)";

                connection.Execute(insertSql, model);

                return RedirectToAction("Login");
            }

            // Trả lại danh sách Tỉnh/Thành nếu Form bị lỗi (không hợp lệ)
            ViewBag.Provinces = connection.Query<Province>("SELECT * FROM Provinces ORDER BY ProvinceName").ToList();
            return View(model);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // ==========================================
        //         CÁC CHỨC NĂNG BỔ SUNG
        // ==========================================

        [HttpGet]
        public IActionResult Profile()
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr)) return RedirectToAction("Login");

            int customerId = int.Parse(customerIdStr);

            using var connection = new SqlConnection(_connectionString);

            // Lấy thông tin user
            string sqlUser = "SELECT * FROM Customers WHERE CustomerID = @Id";
            var user = connection.QueryFirstOrDefault<Customer>(sqlUser, new { Id = customerId });

            // Lấy danh sách tỉnh thành
            string sqlProvinces = "SELECT * FROM Provinces ORDER BY ProvinceName";
            ViewBag.Provinces = connection.Query<Province>(sqlProvinces).ToList();

            return View(user);
        }

        [HttpPost]
        public IActionResult UpdateProfile(Customer model)
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr)) return RedirectToAction("Login");

            int customerId = int.Parse(customerIdStr);

            using var connection = new SqlConnection(_connectionString);

            // Update dữ liệu bằng Dapper
            string updateSql = @"
                UPDATE Customers 
                SET CustomerName = @CustomerName,
                    ContactName = @CustomerName,
                    Phone = @Phone,
                    Address = @Address,
                    Province = @Province
                WHERE CustomerID = @CustomerID";

            // Truyền param động (kết hợp các field từ model và CustomerID)
            int rowsAffected = connection.Execute(updateSql, new
            {
                model.CustomerName,
                model.Phone,
                model.Address,
                model.Province,
                CustomerID = customerId
            });

            if (rowsAffected > 0)
            {
                HttpContext.Session.SetString("CustomerName", model.CustomerName);
                TempData["Success"] = "Cập nhật thông tin cá nhân thành công!";
            }
            else
            {
                TempData["Error"] = "Lỗi: Không tìm thấy tài khoản để cập nhật.";
            }

            return RedirectToAction("Profile");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return RedirectToAction("Profile");
        }

        [HttpPost]
        public IActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr)) return RedirectToAction("Login");

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Lỗi: Xác nhận mật khẩu mới không khớp.";
                return RedirectToAction("Profile");
            }

            int customerId = int.Parse(customerIdStr);

            using var connection = new SqlConnection(_connectionString);

            // Lấy mật khẩu cũ từ DB ra để so sánh
            string getPassSql = "SELECT Password FROM Customers WHERE CustomerID = @Id";
            string currentPasswordInDb = connection.ExecuteScalar<string>(getPassSql, new { Id = customerId });

            if (currentPasswordInDb == oldPassword)
            {
                // Cập nhật mật khẩu mới
                string updateSql = "UPDATE Customers SET Password = @NewPassword WHERE CustomerID = @Id";
                connection.Execute(updateSql, new { NewPassword = newPassword, Id = customerId });

                TempData["Success"] = "Đổi mật khẩu thành công!";
            }
            else
            {
                TempData["Error"] = "Lỗi: Mật khẩu cũ không chính xác.";
            }

            return RedirectToAction("Profile");
        }
    }
}