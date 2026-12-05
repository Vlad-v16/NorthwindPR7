using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NorthwindPR7.Data;
using NorthwindPR7.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<SqlQueryLog>();
builder.Services.AddScoped<SqlCaptureInterceptor>();

builder.Services.AddDbContext<NorthwindPr7Context>((sp, options) =>
{
    var connectionString = builder.Configuration.GetConnectionString("NorthwindPR7");
    options.UseSqlServer(connectionString)
           .AddInterceptors(sp.GetRequiredService<SqlCaptureInterceptor>())
           .EnableSensitiveDataLogging();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "NorthwindPR7 — ПР 3.3 (7) ORM / EF Core API",
        Version = "v1",
        Description = "ASP.NET Core Web API з EF Core (Database-First + Міграції), LINQ-запитами (Варіант 1, запити 3-6), CRUD пов'язаних даних та демонстрацією Eager/Lazy loading, Change Tracking і N+1."
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "NorthwindPR7 API v1");
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();
app.MapControllers();

app.Run();
