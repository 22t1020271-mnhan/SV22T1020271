using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020271.DataLayers.Interfaces;
using SV22T1020271.Models.Catalog;
using SV22T1020271.Models.Common;

namespace SV22T1020271.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho mặt hàng
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách mặt hàng có lọc theo Loại hàng, Nhà cung cấp và Giá
        /// </summary>
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            // Bổ sung đầy đủ tham số để Dapper truyền vào SQL
            var parameters = new
            {
                keyword = "%" + (input.SearchValue ?? "") + "%",
                categoryID = input.CategoryID,
                supplierID = input.SupplierID,
                minPrice = input.MinPrice,
                maxPrice = input.MaxPrice,
                offset = (input.Page - 1) * input.PageSize,
                pagesize = input.PageSize
            };

            // 1. SQL tính tổng số dòng (phải có các điều kiện lọc giống hệt câu SELECT)
            string sqlCount = @"SELECT COUNT(*)
                                FROM Products
                                WHERE (@keyword = N'' OR ProductName LIKE @keyword)
                                  AND (@categoryID = 0 OR CategoryID = @categoryID)
                                  AND (@supplierID = 0 OR SupplierID = @supplierID)
                                  AND (Price >= @minPrice)
                                  AND (@maxPrice <= 0 OR Price <= @maxPrice)";

            int rowCount = await connection.ExecuteScalarAsync<int>(sqlCount, parameters);

            // 2. SQL lấy dữ liệu phân trang
            string sqlList = @"SELECT *
                               FROM Products
                               WHERE (@keyword = N'' OR ProductName LIKE @keyword)
                                 AND (@categoryID = 0 OR CategoryID = @categoryID)
                                 AND (@supplierID = 0 OR SupplierID = @supplierID)
                                 AND (Price >= @minPrice)
                                 AND (@maxPrice <= 0 OR Price <= @maxPrice)
                               ORDER BY ProductName
                               OFFSET @offset ROWS
                               FETCH NEXT @pagesize ROWS ONLY";

            var data = await connection.QueryAsync<Product>(sqlList, parameters);

            return new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data.ToList()
            };
        }

        // --- CÁC HÀM KHÁC GIỮ NGUYÊN NHƯ CŨ ---

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<Product>(
                @"SELECT * FROM Products WHERE ProductID = @productID", new { productID });
        }

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO Products (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                           VALUES (@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"UPDATE Products SET ProductName = @ProductName, ProductDescription = @ProductDescription, 
                  SupplierID = @SupplierID, CategoryID = @CategoryID, Unit = @Unit, Price = @Price, 
                  Photo = @Photo, IsSelling = @IsSelling WHERE ProductID = @ProductID", data);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(@"DELETE FROM Products WHERE ProductID = @productID", new { productID });
            return rows > 0;
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            int count = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM OrderDetails WHERE ProductID = @productID", new { productID });
            return count > 0;
        }

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            var data = await connection.QueryAsync<ProductAttribute>(
                @"SELECT * FROM ProductAttributes WHERE ProductID = @productID", new { productID });
            return data.ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(
                @"SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID", new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductAttributes(ProductID, AttributeName, AttributeValue, DisplayOrder)
                           VALUES(@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"UPDATE ProductAttributes SET AttributeName = @AttributeName, AttributeValue = @AttributeValue, 
                  DisplayOrder = @DisplayOrder WHERE AttributeID = @AttributeID", data);
            return rows > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(@"DELETE FROM ProductAttributes WHERE AttributeID = @attributeID", new { attributeID });
            return rows > 0;
        }

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            var data = await connection.QueryAsync<ProductPhoto>(@"SELECT * FROM ProductPhotos WHERE ProductID = @productID", new { productID });
            return data.ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(@"SELECT * FROM ProductPhotos WHERE PhotoID = @photoID", new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductPhotos(ProductID, Photo, Description, DisplayOrder, IsHidden)
                           VALUES(@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"UPDATE ProductPhotos SET Photo = @Photo, Description = @Description, 
                  DisplayOrder = @DisplayOrder, IsHidden = @IsHidden WHERE PhotoID = @PhotoID", data);
            return rows > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(@"DELETE FROM ProductPhotos WHERE PhotoID = @photoID", new { photoID });
            return rows > 0;
        }
    }
}