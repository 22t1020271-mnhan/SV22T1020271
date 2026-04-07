using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using SV22T1020271.Shop.Models;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Dapper;

namespace SV22T1020271.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly string _connectionString;

        public HomeController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("LiteCommerceDB");
        }

        // Hiển thị danh sách và tìm kiếm
        public IActionResult Index(string searchName = "", int? categoryId = null, decimal? minPrice = null, decimal? maxPrice = null)
        {
            using var connection = new SqlConnection(_connectionString);

            // 1. Tạo câu truy vấn động bằng DynamicParameters của Dapper
            string sql = "SELECT * FROM Products WHERE 1=1";
            var parameters = new DynamicParameters();

            if (!string.IsNullOrEmpty(searchName))
            {
                sql += " AND ProductName LIKE @SearchName";
                parameters.Add("SearchName", $"%{searchName}%");
            }

            if (categoryId.HasValue)
            {
                sql += " AND CategoryID = @CategoryId";
                parameters.Add("CategoryId", categoryId.Value);
            }

            if (minPrice.HasValue)
            {
                sql += " AND Price >= @MinPrice";
                parameters.Add("MinPrice", minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                sql += " AND Price <= @MaxPrice";
                parameters.Add("MaxPrice", maxPrice.Value);
            }

            // Thực thi truy vấn lấy danh sách sản phẩm
            var products = connection.Query<Product>(sql, parameters).ToList();

            // 2. Truy vấn danh sách Category cho Dropdown
            var categories = connection.Query<Category>("SELECT * FROM Categories").ToList();

            ViewBag.SearchName = searchName;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Categories = new SelectList(categories, "CategoryID", "CategoryName", categoryId);

            return View(products);
        }

        public IActionResult Details(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            // Lấy chi tiết một sản phẩm
            string sql = "SELECT * FROM Products WHERE ProductID = @Id";
            var product = connection.QueryFirstOrDefault<Product>(sql, new { Id = id });

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
    }
}