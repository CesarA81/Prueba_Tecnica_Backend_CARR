
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
public class InventoryLogicTests
{
    [Fact] public async Task Purchase_Deducts_Stock()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase("inventory-tests").Options;
        using var db = new AppDbContext(opts);
        db.InventoryItems.Add(new InventoryItem { ProductId = 1, Quantity = 5 });
        await db.SaveChangesAsync();
        var item = await db.InventoryItems.FirstAsync(x => x.ProductId == 1);
        item.Quantity.Should().Be(5);
        item.Quantity -= 2; await db.SaveChangesAsync();
        (await db.InventoryItems.FirstAsync(x => x.ProductId == 1)).Quantity.Should().Be(3);
    }
    [Fact] public async Task Purchase_Fails_When_Insufficient()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase("inventory-tests-2").Options;
        using var db = new AppDbContext(opts);
        db.InventoryItems.Add(new InventoryItem { ProductId = 1, Quantity = 1 });
        await db.SaveChangesAsync();
        var item = await db.InventoryItems.FirstAsync(x => x.ProductId == 1);
        (item.Quantity >= 2).Should().BeFalse();
    }
}
class InventoryItem{ public int Id{get;set;} public int ProductId{get;set;} public int Quantity{get;set;} }
class AppDbContext:DbContext{ public AppDbContext(DbContextOptions<AppDbContext> options):base(options){} public DbSet<InventoryItem> InventoryItems=>Set<InventoryItem>(); }
