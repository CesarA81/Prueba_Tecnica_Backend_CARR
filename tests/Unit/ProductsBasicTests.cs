
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
public class ProductsBasicTests
{
    [Fact] public async Task Create_Product_Persists()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase("products-tests").Options;
        using var db = new AppDbContext(opts);
        var p = new Product { Name = "Phone", Price = 999 };
        db.Products.Add(p); await db.SaveChangesAsync();
        (await db.Products.CountAsync()).Should().Be(1);
        p.Id.Should().BeGreaterThan(0);
    }
}
class Product{ public int Id{get;set;} public string Name{get;set;}=default!; public decimal Price{get;set;} public string? Description{get;set;} }
class AppDbContext:DbContext{ public AppDbContext(DbContextOptions<AppDbContext> options):base(options){} public DbSet<Product> Products=>Set<Product>(); }
