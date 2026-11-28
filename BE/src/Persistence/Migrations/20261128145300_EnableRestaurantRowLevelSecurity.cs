namespace OnePortal.Persistence.Migrations;

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261128145300_EnableRestaurantRowLevelSecurity")]
public sealed class EnableRestaurantRowLevelSecurity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            REVOKE ALL ON SCHEMA restaurant FROM PUBLIC;
            ALTER TABLE restaurant."DiningTables" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."Ingredients" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."MenuCategories" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."MenuItems" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."Profiles" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."Reservations" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."StockDocuments" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."StockLines" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."RecipeLines" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."SaleLines" ENABLE ROW LEVEL SECURITY;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE restaurant."DiningTables" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."Ingredients" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."MenuCategories" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."MenuItems" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."Profiles" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."Reservations" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."StockDocuments" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."StockLines" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."RecipeLines" DISABLE ROW LEVEL SECURITY;
            ALTER TABLE restaurant."SaleLines" DISABLE ROW LEVEL SECURITY;
            """);
    }
}
