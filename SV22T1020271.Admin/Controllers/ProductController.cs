using Microsoft.AspNetCore.Mvc;
using SV22T1020271.BusinessLayers;
using SV22T1020271.Models.Catalog;
using SV22T1020271.Models.Common;

namespace SV22T1020271.Admin.Controllers
{
    public class ProductController : Controller
    {
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>("ProductSearchInput");

            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.MinPrice < 0 || input.MaxPrice < 0)
            {
                ViewBag.ErrorMessage = "Giá tiền không hợp lệ (không được nhỏ hơn 0)";

                return PartialView(new PagedResult<Product>()
                {
                    Page = input.Page,
                    PageSize = input.PageSize,
                    RowCount = 0,
                    DataItems = new List<Product>()
                });
            }

            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;
            input.SearchValue ??= "";

            var result = await CatalogDataService.ListProductsAsync(input);

            if (result.RowCount == 0)
            {
                ViewBag.ErrorMessage = "Không có mặt hàng nào phù hợp với yêu cầu tìm kiếm của bạn";
            }

            ApplicationContext.SetSessionData("ProductSearchInput", input);

            return PartialView(result);
        }

        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết sản phẩm";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Thêm sản phẩm";
            var model = new Product() { ProductID = 0, IsSelling = true };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật sản phẩm";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            ViewBag.ProductID = id;
            ViewBag.ProductPhotos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.ProductAttributes = await CatalogDataService.ListAttributesAsync(id);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

                if (string.IsNullOrWhiteSpace(data.ProductDescription))
                    ModelState.AddModelError(nameof(data.ProductDescription), "Vui lòng nhập mô tả mặt hàng");

                if (data.CategoryID <= 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

                if (data.SupplierID <= 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                if (data.Price <= 0)
                    ModelState.AddModelError(nameof(data.Price), "Vui lòng nhập giá bán");

                if (uploadPhoto != null && uploadPhoto.Length > 0)
                {
                    string extension = Path.GetExtension(uploadPhoto.FileName);
                    string fileName = $"{Guid.NewGuid()}{extension}";
                    string folder = Path.Combine(ApplicationContext.WWWRootPath, "images", "products");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                    string filePath = Path.Combine(folder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create)) { await uploadPhoto.CopyToAsync(stream); }
                    data.Photo = fileName;
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.Message = data.ProductID == 0 ? "Bổ sung mặt hàng không thành công" : "Cập nhật mặt hàng không thành công";
                    ViewBag.ProductID = data.ProductID;
                    ViewBag.ProductPhotos = data.ProductID > 0 ? await CatalogDataService.ListPhotosAsync(data.ProductID) : new List<ProductPhoto>();
                    ViewBag.ProductAttributes = data.ProductID > 0 ? await CatalogDataService.ListAttributesAsync(data.ProductID) : new List<ProductAttribute>();
                    return View("Edit", data);
                }

                if (data.ProductID == 0) await CatalogDataService.AddProductAsync(data);
                else await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Lỗi hệ thống. Vui lòng thử lại sau.");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Product data)
        {
            await CatalogDataService.DeleteProductAsync(data.ProductID);
            return RedirectToAction("Index");
        }

        // ===================================================================
        // CÁC HÀM XỬ LÝ QUẢN LÝ ẢNH SẢN PHẨM (PHOTO)
        // ===================================================================

        public IActionResult CreatePhoto(int id)
        {
            var model = new ProductPhoto()
            {
                ProductID = id,
                PhotoID = 0,
                IsHidden = false
            };
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
                return RedirectToAction("Edit", new { id = id });
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            if (string.IsNullOrWhiteSpace(data.Description))
                ModelState.AddModelError(nameof(data.Description), "Vui lòng nhập mô tả ảnh");

            if (data.DisplayOrder <= 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị phải lớn hơn 0");

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string extension = Path.GetExtension(uploadPhoto.FileName);
                string fileName = $"{Guid.NewGuid()}{extension}";
                string folder = Path.Combine(ApplicationContext.WWWRootPath, "images", "products");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                string filePath = Path.Combine(folder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create)) { await uploadPhoto.CopyToAsync(stream); }
                data.Photo = fileName;
            }
            else if (data.PhotoID == 0)
            {
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn file ảnh");
            }

            if (!ModelState.IsValid)
            {
                return View("EditPhoto", data);
            }

            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction("Edit", new { id = id });
        }

        // ===================================================================
        // CÁC HÀM XỬ LÝ QUẢN LÝ THUỘC TÍNH SẢN PHẨM (ATTRIBUTE)
        // ===================================================================

        public IActionResult CreateAttribute(int id)
        {
            var model = new ProductAttribute()
            {
                ProductID = id,
                AttributeID = 0
            };
            return View("EditAttribute", model);
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
                return RedirectToAction("Edit", new { id = id });
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");

            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị thuộc tính");

            if (data.DisplayOrder <= 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị phải lớn hơn 0");

            if (!ModelState.IsValid)
            {
                return View("EditAttribute", data);
            }

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id = id });
        }
    }
}