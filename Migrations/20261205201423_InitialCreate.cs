using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NorthwindPR7.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Baseline-міграція для існуючої БД NorthwindPR7 (Database-First).
            // Таблиці вже створені SQL-скриптом, тому Up() порожній,
            // а поточний стан схеми зафіксовано у NorthwindPr7ContextModelSnapshot.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Baseline-міграція не видаляє вихідні таблиці NorthwindPR7.
        }
    }
}
