using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindPR7.Data;
using NorthwindPR7.Models;
using NorthwindPR7.Services;

namespace NorthwindPR7.Controllers;

public record ProductInputDto(
    [Required, StringLength(40)] string ProductName,
    decimal? UnitPrice = 10.00m,
    short? UnitsInStock = 25,
    bool Discontinued = false,
    [StringLength(250)] string? Notes = null
);

public record CategoryWithProductsCreateDto(
    [Required, StringLength(15)] string CategoryName,
    string? Description,
    List<ProductInputDto> Products
);

public record ProductUpdateItemDto(
    int? ProductId,
    [Required, StringLength(40)] string ProductName,
    decimal? UnitPrice,
    short? UnitsInStock,
    bool Discontinued,
    [StringLength(250)] string? Notes
);

public record CategoryWithProductsUpdateDto(
    [Required, StringLength(15)] string CategoryName,
    string? Description,
    List<ProductUpdateItemDto> Products
);

[ApiController]
[Route("api/crud")]
[Tags("2. CRUD та робота з пов'язаними даними (Category -> Products)")]
public class CategoriesProductsController : ControllerBase
{
    private readonly NorthwindPr7Context _db;
    private readonly SqlQueryLog _sqlLog;

    public CategoriesProductsController(NorthwindPr7Context db, SqlQueryLog sqlLog)
    {
        _db = db;
        _sqlLog = sqlLog;
    }

    /// <summary>
    /// Отримати всі категорії разом із пов'язаними продуктами (Eager Loading через .Include()).
    /// </summary>
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategoriesWithProducts()
    {
        _sqlLog.Clear();

        var categories = await _db.Categories
            .AsNoTracking()
            .Include(c => c.Products)
            .OrderByDescending(c => c.CategoryId)
            .Select(c => new
            {
                c.CategoryId,
                c.CategoryName,
                c.Description,
                ProductsCount = c.Products.Count,
                Products = c.Products.Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.UnitPrice,
                    p.UnitsInStock,
                    p.Discontinued,
                    p.Notes
                }).ToList()
            })
            .ToListAsync();

        return Ok(new
        {
            count = categories.Count,
            sqlQueries = _sqlLog.Queries,
            data = categories
        });
    }

    /// <summary>
    /// Отримати одну категорію з її продуктами за ID.
    /// </summary>
    [HttpGet("categories/{id:int}")]
    public async Task<IActionResult> GetCategoryById(int id)
    {
        _sqlLog.Clear();

        var category = await _db.Categories
            .AsNoTracking()
            .Include(c => c.Products)
            .Where(c => c.CategoryId == id)
            .Select(c => new
            {
                c.CategoryId,
                c.CategoryName,
                c.Description,
                Products = c.Products.Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.UnitPrice,
                    p.UnitsInStock,
                    p.Discontinued,
                    p.Notes
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (category is null)
            return NotFound(new { message = $"Категорію з ID={id} не знайдено." });

        return Ok(new
        {
            sqlQueries = _sqlLog.Queries,
            data = category
        });
    }

    /// <summary>
    /// CREATE пов'язаних даних: створює нову категорію разом із вкладеними продуктами в одній транзакції.
    /// </summary>
    [HttpPost("categories/with-products")]
    public async Task<IActionResult> CreateCategoryWithProducts([FromBody] CategoryWithProductsCreateDto dto)
    {
        _sqlLog.Clear();

        var category = new Category
        {
            CategoryName = dto.CategoryName,
            Description = dto.Description,
            Products = dto.Products.Select(p => new Product
            {
                ProductName = p.ProductName,
                UnitPrice = p.UnitPrice,
                UnitsInStock = p.UnitsInStock,
                Discontinued = p.Discontinued,
                Notes = p.Notes
            }).ToList()
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCategoryById), new { id = category.CategoryId }, new
        {
            message = "Категорію та пов'язані продукти успішно створено в одній транзакції.",
            sqlQueries = _sqlLog.Queries,
            data = new
            {
                category.CategoryId,
                category.CategoryName,
                category.Description,
                Products = category.Products.Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.UnitPrice,
                    p.UnitsInStock,
                    p.Discontinued,
                    p.Notes
                })
            }
        });
    }

    /// <summary>
    /// UPDATE пов'язаних даних: оновлює категорію, змінює існуючі продукти, додає нові або видаляє зайві.
    /// </summary>
    [HttpPut("categories/{id:int}/with-products")]
    public async Task<IActionResult> UpdateCategoryWithProducts(int id, [FromBody] CategoryWithProductsUpdateDto dto)
    {
        _sqlLog.Clear();

        var category = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.CategoryId == id);

        if (category is null)
            return NotFound(new { message = $"Категорію з ID={id} не знайдено." });

        category.CategoryName = dto.CategoryName;
        category.Description = dto.Description;

        var incomingIds = dto.Products
            .Where(p => p.ProductId.HasValue)
            .Select(p => p.ProductId!.Value)
            .ToHashSet();

        // Видалити продукти, яких немає в оновленому списку (якщо на них немає посилань в Order Details)
        var toRemove = category.Products.Where(p => !incomingIds.Contains(p.ProductId)).ToList();
        foreach (var rem in toRemove)
        {
            var hasOrders = await _db.OrderDetails.AnyAsync(od => od.ProductId == rem.ProductId);
            if (hasOrders)
            {
                return Conflict(new
                {
                    message = $"Неможливо видалити продукт '{rem.ProductName}' (ID={rem.ProductId}), бо він використовується в Order Details."
                });
            }
            _db.Products.Remove(rem);
        }

        // Оновити існуючі або додати нові продукти
        foreach (var item in dto.Products)
        {
            var existing = item.ProductId.HasValue
                ? category.Products.FirstOrDefault(p => p.ProductId == item.ProductId.Value)
                : null;

            if (existing is not null)
            {
                existing.ProductName = item.ProductName;
                existing.UnitPrice = item.UnitPrice;
                existing.UnitsInStock = item.UnitsInStock;
                existing.Discontinued = item.Discontinued;
                existing.Notes = item.Notes;
            }
            else
            {
                category.Products.Add(new Product
                {
                    ProductName = item.ProductName,
                    UnitPrice = item.UnitPrice,
                    UnitsInStock = item.UnitsInStock,
                    Discontinued = item.Discontinued,
                    Notes = item.Notes
                });
            }
        }

        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Категорію та пов'язані продукти успішно оновлено.",
            sqlQueries = _sqlLog.Queries,
            data = new
            {
                category.CategoryId,
                category.CategoryName,
                category.Description,
                Products = category.Products.Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.UnitPrice,
                    p.UnitsInStock,
                    p.Discontinued,
                    p.Notes
                })
            }
        });
    }

    /// <summary>
    /// DELETE пов'язаних даних: видаляє пов'язані продукти та саму категорію в одній транзакції.
    /// </summary>
    [HttpDelete("categories/{id:int}/with-products")]
    public async Task<IActionResult> DeleteCategoryWithProducts(int id)
    {
        _sqlLog.Clear();

        var category = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.CategoryId == id);

        if (category is null)
            return NotFound(new { message = $"Категорію з ID={id} не знайдено." });

        var productIds = category.Products.Select(p => p.ProductId).ToList();
        if (productIds.Count > 0)
        {
            var hasOrderRefs = await _db.OrderDetails.AnyAsync(od => productIds.Contains(od.ProductId));
            if (hasOrderRefs)
            {
                return Conflict(new
                {
                    message = "Цю категорію не можна видалити, оскільки її продукти фігурують у таблиці Order Details. Для тесту видалення створіть нову категорію з продуктами."
                });
            }

            _db.Products.RemoveRange(category.Products);
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = $"Категорію '{category.CategoryName}' (ID={id}) та {productIds.Count} пов'язаних продуктів успішно видалено.",
            deletedCategoryId = id,
            deletedProductsCount = productIds.Count,
            sqlQueries = _sqlLog.Queries
        });
    }

    /// <summary>
    /// Базовий CRUD: оновити колонку Notes (додану другою міграцією) для будь-якого продукту.
    /// </summary>
    [HttpPatch("products/{id:int}/notes")]
    public async Task<IActionResult> UpdateProductNotes(int id, [FromBody] string? notes)
    {
        _sqlLog.Clear();

        var product = await _db.Products.FindAsync(id);
        if (product is null)
            return NotFound(new { message = $"Продукт з ID={id} не знайдено." });

        product.Notes = notes;
        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Колонку Notes (додану міграцією AddProductNotes) успішно оновлено.",
            sqlQueries = _sqlLog.Queries,
            data = new { product.ProductId, product.ProductName, product.Notes }
        });
    }
}
