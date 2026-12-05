using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindPR7.Data;
using NorthwindPR7.Services;

namespace NorthwindPR7.Controllers;

[ApiController]
[Route("api/queries")]
[Tags("1. ЛР 2 — Запити 3-6 (Варіант 1, LINQ)")]
public class QueriesController : ControllerBase
{
    private readonly NorthwindPr7Context _db;
    private readonly SqlQueryLog _sqlLog;

    public QueriesController(NorthwindPr7Context db, SqlQueryLog sqlLog)
    {
        _db = db;
        _sqlLog = sqlLog;
    }

    /// <summary>
    /// Запит 3: Підрахувати кількість замовлень для кожного клієнта.
    /// </summary>
    [HttpGet("3")]
    public async Task<IActionResult> Query3OrdersPerCustomer()
    {
        _sqlLog.Clear();

        var data = await _db.Customers
            .AsNoTracking()
            .Select(c => new
            {
                c.CustomerId,
                c.CompanyName,
                c.Country,
                OrdersCount = c.Orders.Count()
            })
            .OrderByDescending(x => x.OrdersCount)
            .ThenBy(x => x.CompanyName)
            .ToListAsync();

        return Ok(new
        {
            queryNumber = 3,
            title = "Підрахувати кількість замовлень для кожного клієнта",
            rowCount = data.Count,
            sqlQueries = _sqlLog.Queries,
            data
        });
    }

    /// <summary>
    /// Запит 4: Створити звіт для всіх замовлень 1996 року та їх клієнтів (152 рядки, використовуючи Join-и).
    /// </summary>
    [HttpGet("4")]
    public async Task<IActionResult> Query4Orders1996WithCustomers()
    {
        _sqlLog.Clear();

        var data = await (
            from o in _db.Orders.AsNoTracking()
            join c in _db.Customers.AsNoTracking() on o.CustomerId equals c.CustomerId
            where o.OrderDate.HasValue && o.OrderDate.Value.Year == 1996
            orderby o.OrderDate, o.OrderId
            select new
            {
                o.OrderId,
                OrderDate = o.OrderDate!.Value.ToString("yyyy-MM-dd"),
                c.CustomerId,
                c.CompanyName,
                c.ContactName,
                c.Country,
                o.ShipCity,
                o.Freight
            }
        ).ToListAsync();

        return Ok(new
        {
            queryNumber = 4,
            title = "Звіт для всіх замовлень 1996 року та їх клієнтів (LINQ Join, очікується 152 рядки)",
            rowCount = data.Count,
            sqlQueries = _sqlLog.Queries,
            data
        });
    }

    /// <summary>
    /// Запит 5: Знайти 10 найпопулярніших продуктів (Підказка: #1 — "Côte de Blaye").
    /// </summary>
    [HttpGet("5")]
    public async Task<IActionResult> Query5Top10Products()
    {
        _sqlLog.Clear();

        var data = await _db.OrderDetails
            .AsNoTracking()
            .GroupBy(od => new { od.ProductId, od.Product.ProductName })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.ProductName,
                TotalQuantitySold = g.Sum(x => (int)x.Quantity),
                TotalRevenue = Math.Round(
                    g.Sum(x => x.UnitPrice * x.Quantity * (1m - (decimal)x.Discount)), 2)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .Take(10)
            .ToListAsync();

        return Ok(new
        {
            queryNumber = 5,
            title = "10 найпопулярніших продуктів за обсягом продажів (лідер — Côte de Blaye)",
            rowCount = data.Count,
            sqlQueries = _sqlLog.Queries,
            data
        });
    }

    /// <summary>
    /// Запит 6: Отримати список продуктів, яких немає в наявності, і назву категорії кожного продукту (5 рядків, підзапити).
    /// </summary>
    [HttpGet("6")]
    public async Task<IActionResult> Query6OutOfStockProductsWithSubquery()
    {
        _sqlLog.Clear();

        var data = await _db.Products
            .AsNoTracking()
            .Where(p => p.UnitsInStock == 0)
            .OrderBy(p => p.ProductName)
            .Select(p => new
            {
                p.ProductId,
                p.ProductName,
                p.UnitPrice,
                p.UnitsInStock,
                p.Discontinued,
                CategoryName = _db.Categories
                    .Where(c => c.CategoryId == p.CategoryId)
                    .Select(c => c.CategoryName)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return Ok(new
        {
            queryNumber = 6,
            title = "Продукти, яких немає в наявності, та їх категорія (LINQ-підзапит, очікується 5 рядків)",
            rowCount = data.Count,
            sqlQueries = _sqlLog.Queries,
            data
        });
    }
}
