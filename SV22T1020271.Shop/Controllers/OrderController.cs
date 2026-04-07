using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using SV22T1020271.Shop.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using Dapper;

namespace SV22T1020271.Shop.Controllers
{
    public class OrderController : Controller
    {
        private readonly string _connectionString;
        private const string CART_KEY = "MyShoppingCart";

        // Tiêm IConfiguration để lấy chuỗi kết nối
        public OrderController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LiteCommerceDB");
        }

        public IActionResult Index()
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
                return RedirectToAction("Login", "Account");

            int customerId = int.Parse(customerIdStr);

            using var connection = new SqlConnection(_connectionString);

            // Lấy danh sách đơn hàng của khách hàng, sắp xếp mới nhất lên đầu
            string sql = "SELECT * FROM Orders WHERE CustomerID = @CustomerId ORDER BY OrderTime DESC";
            var orders = connection.Query<Order>(sql, new { CustomerId = customerId }).ToList();

            return View(orders);
        }

        public IActionResult Details(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            // 1. Lấy thông tin đơn hàng
            string sqlOrder = "SELECT * FROM Orders WHERE OrderID = @Id";
            var order = connection.QueryFirstOrDefault<Order>(sqlOrder, new { Id = id });

            if (order == null) return NotFound();

            // 2. Lấy chi tiết đơn hàng (JOIN 2 bảng OrderDetails và Products)
            string sqlDetails = @"
                SELECT d.ProductID, p.ProductName, p.Photo, d.Quantity, d.SalePrice
                FROM OrderDetails d
                JOIN Products p ON d.ProductID = p.ProductID
                WHERE d.OrderID = @Id";

            var details = connection.Query<OrderDetailViewModel>(sqlDetails, new { Id = id }).ToList();

            ViewBag.Order = order;
            return View(details);
        }

        public IActionResult Checkout()
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
                return RedirectToAction("Login", "Account");

            var cart = GetCartItems();
            if (cart.Count == 0) return RedirectToAction("Index", "Cart");

            using var connection = new SqlConnection(_connectionString);

            // Lấy danh sách tỉnh thành
            string sqlProvinces = "SELECT * FROM Provinces ORDER BY ProvinceName";
            ViewBag.Provinces = connection.Query<Province>(sqlProvinces).ToList();

            return View(cart);
        }

        [HttpPost]
        public IActionResult PlaceOrder(string deliveryAddress, string deliveryProvince)
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr)) return RedirectToAction("Login", "Account");

            var cart = GetCartItems();
            if (cart.Count == 0) return RedirectToAction("Index", "Home");

            using var connection = new SqlConnection(_connectionString);

            // Bắt buộc phải Mở kết nối trước khi bắt đầu Transaction
            connection.Open();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 1. Tạo đơn hàng và lấy OrderID vừa được sinh ra (SCOPE_IDENTITY)
                string sqlInsertOrder = @"
                    INSERT INTO Orders (CustomerID, OrderTime, DeliveryAddress, DeliveryProvince, Status)
                    VALUES (@CustomerID, @OrderTime, @DeliveryAddress, @DeliveryProvince, @Status);
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                var orderParams = new
                {
                    CustomerID = int.Parse(customerIdStr),
                    OrderTime = DateTime.Now,
                    DeliveryAddress = deliveryAddress,
                    DeliveryProvince = deliveryProvince,
                    Status = 1
                };

                // ExecuteScalar trả về giá trị ID vừa tạo
                int newOrderId = connection.ExecuteScalar<int>(sqlInsertOrder, orderParams, transaction);

                // 2. Lưu chi tiết đơn hàng
                string sqlInsertDetail = @"
                    INSERT INTO OrderDetails (OrderID, ProductID, Quantity, SalePrice)
                    VALUES (@OrderID, @ProductID, @Quantity, @SalePrice)";

                foreach (var item in cart)
                {
                    var detailParams = new
                    {
                        OrderID = newOrderId,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.UnitPrice // Đã đồng bộ với thuộc tính của CartItem
                    };

                    // Truyền transaction vào Execute để đảm bảo tính toàn vẹn dữ liệu
                    connection.Execute(sqlInsertDetail, detailParams, transaction);
                }

                // 3. Xác nhận lưu toàn bộ vào DB
                transaction.Commit();

                // 4. Xóa giỏ hàng trong Session
                HttpContext.Session.Remove(CART_KEY);
                HttpContext.Session.SetString("CartCount", "0");

                return View("OrderSuccess");
            }
            catch (Exception ex)
            {
                // Nếu có bất kỳ lỗi nào xảy ra, rollback lại toàn bộ (không lưu đơn, không lưu chi tiết)
                transaction.Rollback();
                return Content($"Có lỗi xảy ra trong quá trình đặt hàng. Vui lòng thử lại. Chi tiết lỗi: {ex.Message}");
            }
        }

        private List<CartItem> GetCartItems()
        {
            var sessionCart = HttpContext.Session.GetString(CART_KEY);
            return sessionCart != null ? JsonConvert.DeserializeObject<List<CartItem>>(sessionCart) : new List<CartItem>();
        }
    }
}