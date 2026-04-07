using Microsoft.AspNetCore.Mvc;
using SV22T1020271.BusinessLayers;
using SV22T1020271.Models.Catalog;
using SV22T1020271.Models.Sales;
using System.Threading.Tasks;

namespace SV22T1020271.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    public class OrderController : Controller
    {
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>("OrderSearchInput");

            if (input == null)
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0,
                    DateFrom = null,
                    DateTo = null
                };

            return View(input);
        }

        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;
            input.SearchValue ??= "";

            var data = await OrderDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData("OrderSearchInput", input);
            return PartialView(data);
        }

        private const string SEARCH_PRODUCT = "SearchProductToSale";

        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }
            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = 3;
            input.SearchValue ??= "";

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
            return PartialView(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return PartialView(cart);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var data = await OrderDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction(nameof(Index));

            var details = await OrderDataService.ListOrderDetailsAsync(id);
            ViewBag.Details = details;

            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            if (productId <= 0) return Json(new ApiResult(0, "Mặt hàng không hợp lệ"));
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));
            if (price <= 0) return Json(new ApiResult(0, "Giá bán phải lớn hơn 0"));

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null) return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            if (!product.IsSelling) return Json(new ApiResult(0, "Mặt hàng đã ngừng bán"));

            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png",
                Quantity = quantity,
                SalePrice = price
            };

            ShoppingCartHelper.AddItemToCart(item);
            return Json(new ApiResult(1, ""));
        }

        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartHelper.GetCartItem(productId);
            if (item == null) return Content("Không tìm thấy mặt hàng trong giỏ");
            return PartialView(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));
            if (salePrice <= 0) return Json(new ApiResult(0, "Giá hàng phải lớn hơn 0"));

            ShoppingCartHelper.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart.Count == 0) return Json(new ApiResult(0, "Giỏ hàng đang trống"));
            if (string.IsNullOrWhiteSpace(province)) return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành"));
            if (string.IsNullOrWhiteSpace(address)) return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            var order = new Order()
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province,
                DeliveryAddress = address
            };

            int orderID = await OrderDataService.CreateOrderAsync(order);
            foreach (var item in cart)
            {
                await OrderDataService.AddOrderDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice,
                });
            }

            ShoppingCartHelper.ClearCart();
            return Json(new ApiResult(orderID, ""));
        }

        public IActionResult DeleteCartItem(int productId = 0)
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.RemoveItemFromCart(productId);
                return Json(new ApiResult(1, ""));
            }
            ViewBag.ProductID = productId;
            return PartialView();
        }

        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.ClearCart();
                return Json(new ApiResult(1, ""));
            }
            return PartialView();
        }

        public async Task<IActionResult> Accept(int id)
        {
            // Mặc định EmployeeID = 1 (nên lấy từ Session người dùng đăng nhập)
            await OrderDataService.AcceptOrderAsync(id, 1);
            return RedirectToAction(nameof(Detail), new { id });
        }

        // =========================================================================
        // SỬA LẠI CHỨC NĂNG GIAO HÀNG (SHIPPING)
        // =========================================================================

        /// <summary>
        /// GET: Hiển thị giao diện để chọn người giao hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Shipping(int id)
        {
            var data = await OrderDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction(nameof(Index));

            return View(data);
        }

        /// <summary>
        /// POST: Thực hiện cập nhật trạng thái đơn hàng sang Đang giao hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID = 0)
        {
            if (shipperID <= 0)
            {
                // Nếu chưa chọn shipper, quay lại trang chọn và báo lỗi
                ModelState.AddModelError("shipperID", "Vui lòng chọn người giao hàng");
                var data = await OrderDataService.GetOrderAsync(id);
                return View(data);
            }

            // 1. Cập nhật trạng thái
            await OrderDataService.ShippingOrderAsync(id, shipperID);

            // 2. Ghi nhận câu thông báo thành công để mang sang trang Chi tiết
            TempData["SuccessMessage"] = "Đã ghi nhận chuyển tiếp đơn hàng cho Shipper thành công!";

            // 3. Quay lại trang chi tiết đơn hàng
            return RedirectToAction(nameof(Detail), new { id });
        }
        // =========================================================================

        public async Task<IActionResult> Finish(int id)
        {
            await OrderDataService.FinishOrderAsync(id);
            return RedirectToAction(nameof(Detail), new { id });
        }

        public async Task<IActionResult> Reject(int id)
        {
            await OrderDataService.RejectOrderAsync(id);
            return RedirectToAction(nameof(Detail), new { id });
        }

        public async Task<IActionResult> Cancel(int id)
        {
            await OrderDataService.CancelOrderAsync(id);
            return RedirectToAction(nameof(Detail), new { id });
        }

        public async Task<IActionResult> Delete(int id)
        {
            await OrderDataService.DeleteOrderAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}