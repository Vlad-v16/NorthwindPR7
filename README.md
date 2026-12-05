# NorthwindPR7 — ПР 3.3 (7): Створення додатку з застосуванням ORM технології

ASP.NET Core Web API додаток на **.NET 10** та **Entity Framework Core** (Database-First + Міграції), підключений до SQL Server бази даних **`NorthwindPR7`**.

## Технології
- **.NET 10** / **ASP.NET Core Web API**
- **Entity Framework Core 10** (`Microsoft.EntityFrameworkCore.SqlServer`, `Tools`, `Design`)
- **MS SQL Server** (`.\SQLEXPRESS`, БД `NorthwindPR7`)
- **Swagger / OpenAPI** (`Swashbuckle.AspNetCore`)
- **Веб-інтерфейс (GUI)** (`wwwroot/index.html`) для зручної демонстрації запитів, CRUD та реального SQL

## Що реалізовано

### 1. Database-First (Scaffolding)
Моделі (`Models/`) та контекст (`Data/NorthwindPr7Context.cs`) згенеровано реверс-інжинірингом із існуючої БД `NorthwindPR7`:
```powershell
dotnet ef dbcontext scaffold "Server=.\SQLEXPRESS;Database=NorthwindPR7;Trusted_Connection=True;TrustServerCertificate=True;" Microsoft.EntityFrameworkCore.SqlServer --output-dir Models --context-dir Data --context NorthwindPr7Context --no-onconfiguring --force
```

### 2. Міграції EF Core
1. `InitialCreate` — baseline-міграція для фіксації існуючої схеми Database-First у `__EFMigrationsHistory`.
2. `AddProductNotes` — додано нову колонку `Notes` (`nvarchar(250)`, nullable) до моделі `Product` і застосовано до БД `NorthwindPR7`.

### 3. Запити 3–6 із ЛР 2 (Варіант 1, через LINQ)
Реалізовані в `Controllers/QueriesController.cs`:
- `GET /api/queries/3` — Підрахунок кількості замовлень для кожного клієнта (91 рядок).
- `GET /api/queries/4` — Звіт для всіх замовлень 1996 року та їх клієнтів із використанням LINQ `join` (**152 рядки**).
- `GET /api/queries/5` — 10 найпопулярніших продуктів за обсягом продажів (лідер — **Côte de Blaye**).
- `GET /api/queries/6` — Продукти, яких немає в наявності (`UnitsInStock == 0`), та назва категорії через LINQ-підзапит (**5 рядків**).

### 4. CRUD пов'язаних даних та концепції ORM
- **CRUD `Category → Products`** (`Controllers/CategoriesProductsController.cs`):
  - `GET /api/crud/categories` — отримання категорій із продуктами (Eager Loading).
  - `POST /api/crud/categories/with-products` — створення категорії разом із вкладеними продуктами (включно з `Notes`).
  - `PUT /api/crud/categories/{id}/with-products` — оновлення категорії та її продуктів.
  - `DELETE /api/crud/categories/{id}/with-products` — видалення пов'язаних продуктів і категорії.
- **Демонстрація ORM** (`Controllers/OrmDemoController.cs`):
  - `GET /api/orm-demo/n-plus-one` — демонстрація проблеми N+1 (9 SQL-запитів).
  - `GET /api/orm-demo/eager-loading` — вирішення через `.Include()` (1 SQL-запит із `LEFT JOIN`).
  - `GET /api/orm-demo/change-tracking` — порівняння `Tracked` (`Unchanged → Modified`) та `AsNoTracking()`.
  - `GET /api/orm-demo/migrations` — перегляд застосованих міграцій.
- **SQL-моніторинг**: `Services/SqlCaptureInterceptor.cs` перехоплює кожен виконаний SQL-запит і повертає його в JSON-відповіді та відображає в GUI.

## Як запустити локально

1. Переконайтеся, що на SQL Server (`.\SQLEXPRESS`) створено БД `NorthwindPR7` (або оновіть рядок підключення в `appsettings.json`).
2. Застосуйте міграції (за потреби):
   ```powershell
   dotnet ef database update
   ```
3. Запустіть додаток:
   ```powershell
   dotnet run --urls http://localhost:5077
   ```
4. Відкрийте у браузері:
   - **Веб-інтерфейс (GUI):** `http://localhost:5077`
   - **Swagger UI:** `http://localhost:5077/swagger`
