using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindPR7.Data;
using NorthwindPR7.Services;

namespace NorthwindPR7.Controllers;

[ApiController]
[Route("api/orm-demo")]
[Tags("3. Демонстрація концепцій ORM (N+1, Eager/Explicit Loading, Change Tracking, Міграції)")]
public class OrmDemoController : ControllerBase
{
    private readonly NorthwindPr7Context _db;
    private readonly SqlQueryLog _sqlLog;

    public OrmDemoController(NorthwindPr7Context db, SqlQueryLog sqlLog)
    {
        _db = db;
        _sqlLog = sqlLog;
    }

    /// <summary>
    /// Демонстрація проблеми N+1 запитів (поведінка, аналогічна Lazy Loading у циклі).
    /// </summary>
    [HttpGet("n-plus-one")]
    public async Task<IActionResult> DemoNPlusOneProblem()
    {
        _sqlLog.Clear();

        // 1 запит: отримуємо всі категорії БЕЗ Include
        var categories = await _db.Categories.OrderBy(c => c.CategoryId).ToListAsync();

        var result = new List<object>();
        // N запитів: для кожної категорії окремий запит до БД за її продуктами (Explicit/Lazy pattern)
        foreach (var category in categories)
        {
            await _db.Entry(category).Collection(c => c.Products).LoadAsync();
            result.Add(new
            {
                category.CategoryId,
                category.CategoryName,
                ProductsCount = category.Products.Count
            });
        }

        return Ok(new
        {
            concept = "Проблема N+1 запитів (Lazy / Explicit loading у циклі)",
            explanation = $"Виконано 1 запит для завантаження {categories.Count} категорій + {categories.Count} окремих запитів для продуктів кожної категорії = {_sqlLog.Queries.Count} SQL-запитів!",
            sqlQueryCount = _sqlLog.Queries.Count,
            sqlQueries = _sqlLog.Queries,
            data = result
        });
    }

    /// <summary>
    /// Вирішення проблеми N+1 через Eager Loading (.Include() + .AsNoTracking()).
    /// </summary>
    [HttpGet("eager-loading")]
    public async Task<IActionResult> DemoEagerLoading()
    {
        _sqlLog.Clear();

        // 1 єдиний SQL-запит з LEFT JOIN
        var categories = await _db.Categories
            .AsNoTracking()
            .Include(c => c.Products)
            .OrderBy(c => c.CategoryId)
            .ToListAsync();

        var result = categories.Select(c => new
        {
            c.CategoryId,
            c.CategoryName,
            ProductsCount = c.Products.Count
        }).ToList();

        return Ok(new
        {
            concept = "Eager Loading (.Include) — вирішення проблеми N+1",
            explanation = $"Усі {categories.Count} категорій та їхні продукти завантажено за {_sqlLog.Queries.Count} SQL-запит через LEFT JOIN!",
            sqlQueryCount = _sqlLog.Queries.Count,
            sqlQueries = _sqlLog.Queries,
            data = result
        });
    }

    /// <summary>
    /// Демонстрація Change Tracking: порівняння відстежуваного запиту (Tracked) та AsNoTracking().
    /// Зміни не зберігаються в БД, щоб не псувати дані.
    /// </summary>
    [HttpGet("change-tracking")]
    public async Task<IActionResult> DemoChangeTracking()
    {
        _sqlLog.Clear();

        // 1. Запит без відстеження (AsNoTracking) — швидше для read-only операцій
        var untrackedProduct = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.ProductId)
            .FirstAsync();

        var trackedCountAfterNoTracking = _db.ChangeTracker.Entries().Count();

        // 2. Запит із відстеженням (за замовчуванням у EF Core)
        var trackedProduct = await _db.Products
            .OrderBy(p => p.ProductId)
            .FirstAsync();

        var stateBeforeEdit = _db.Entry(trackedProduct).State.ToString();
        var originalPrice = trackedProduct.UnitPrice;

        // Змінюємо властивість у пам'яті (SaveChanges НЕ викликаємо)
        trackedProduct.UnitPrice = (originalPrice ?? 0m) + 1.50m;
        _db.ChangeTracker.DetectChanges();

        var entry = _db.Entry(trackedProduct);
        var stateAfterEdit = entry.State.ToString();
        var modifiedProperties = entry.Properties
            .Where(p => p.IsModified)
            .Select(p => new
            {
                property = p.Metadata.Name,
                originalValue = p.OriginalValue,
                currentValue = p.CurrentValue
            })
            .ToList();

        // Відкочуємо зміну в пам'яті
        entry.State = EntityState.Unchanged;

        return Ok(new
        {
            concept = "Change Tracking vs AsNoTracking()",
            explanation = "EF Core автоматично відстежує стан завантажених сутностей (Unchanged -> Modified) та формує UPDATE лише для змінених колонок. AsNoTracking() вимикає трекінг і прискорює read-only запити.",
            asNoTracking = new
            {
                product = untrackedProduct.ProductName,
                trackedEntitiesCount = trackedCountAfterNoTracking
            },
            tracked = new
            {
                product = trackedProduct.ProductName,
                stateBeforeEdit,
                stateAfterEdit,
                modifiedProperties
            },
            sqlQueries = _sqlLog.Queries
        });
    }

    /// <summary>
    /// Інформація про застосовані міграції EF Core та схему БД NorthwindPR7.
    /// </summary>
    [HttpGet("migrations")]
    public async Task<IActionResult> GetMigrationsInfo()
    {
        _sqlLog.Clear();

        var appliedMigrations = (await _db.Database.GetAppliedMigrationsAsync()).ToList();
        var pendingMigrations = (await _db.Database.GetPendingMigrationsAsync()).ToList();

        return Ok(new
        {
            database = _db.Database.GetDbConnection().Database,
            provider = _db.Database.ProviderName,
            appliedMigrations,
            pendingMigrations,
            addedColumnDemo = "Products.Notes (nvarchar(250), NULL) — додано другою міграцією AddProductNotes",
            sqlQueries = _sqlLog.Queries
        });
    }
}
