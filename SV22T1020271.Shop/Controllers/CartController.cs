using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using SV22T1020271.Shop.Models;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using Dapper;

namespace SV22T1020271.Shop.Controllers
{
    public class CartController : Controller
    {
        private readonly string _connectionString;
        private const string CART_KEY = "MyShoppingCart";

        public CartController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LiteCommerceDB");
        }

        // Lấy danh sách giỏ hàng từ Session
        private List<CartItem> GetCartItems()
        {
            var sessionCart = HttpContext.Session.GetString(CART_KEY);
            if (sessionCart != null)
                return JsonConvert.DeserializeObject<List<CartItem>>(sessionCart);
            return new List<CartItem>();
        }

        // Lưu giỏ hàng vào Session VÀ cập nhật số lượng
        private void SaveCart(List<CartItem> cart)
        {
            // 1. Lưu danh sách giỏ hàng
            HttpContext.Session.SetString(CART_KEY, JsonConvert.SerializeObject(cart));

            // 2. Tính tổng số lượng sản phẩm và lưu vào biến CartCount cho Layout
            int totalItems = cart.Sum(c => c.Quantity);
            HttpContext.Session.SetString("CartCount", totalItems.ToString());
        }

        // Hiển thị trang giỏ hàng: Views/Cart/Index.cshtml
        public IActionResult Index()
        {
            return View(GetCartItems());
        }

        // Thêm sản phẩm vào giỏ
        public IActionResult AddToCart(int id, int quantity = 1)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(p => p.ProductID == id);

            if (item == null)
            {
                // Dùng Dapper thay vì _context.Products.Find(id)
                using var connection = new SqlConnection(_connectionString);
                string sql = "SELECT * FROM Products WHERE ProductID = @Id";
                var product = connection.QueryFirstOrDefault<Product>(sql, new { Id = id });

                if (product == null) return NotFound();

                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    UnitPrice = product.Price, // Đã sửa lại thành Price để khớp với CartItem.cs
                    Quantity = quantity
                });
            }
            else
            {
                item.Quantity += quantity;
            }

            // Gọi hàm SaveCart (Nó sẽ tự động lưu và đếm lại số lượng)
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        // Xóa sản phẩm khỏi giỏ
        public IActionResult RemoveFromCart(int id)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(p => p.ProductID == id);
            if (item != null)
            {
                cart.Remove(item);
                // Gọi hàm SaveCart (Nó sẽ tự động lưu và đếm lại số lượng, nếu giỏ trống nó đếm ra 0)
                SaveCart(cart);
            }
            return RedirectToAction("Index");
        }
    }
}