
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(opt => {
    var cs = builder.Configuration.GetConnectionString("Default") ?? "Server=localhost,14333;Database=productsdb;User Id=sa;Password=Your_strong_password123!;TrustServerCertificate=True;";
    opt.UseSqlServer(cs);
});
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
var apiKey = builder.Configuration["API_KEY"] ?? "local-dev-key";
var app = builder.Build();
using (var scope = app.Services.CreateScope()){ var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); db.Database.EnsureCreated(); }
app.Use(async (ctx, next) => { if (!ctx.Request.Headers.TryGetValue("X-Api-Key", out var k) || k != apiKey){ ctx.Response.StatusCode=401; await ctx.Response.WriteAsJsonAsync(new { errors=new[]{ new{status="401",title="Unauthorized",detail="Invalid or missing API key"} } }); return;} await next();});
if (app.Environment.IsDevelopment()){ app.UseSwagger(); app.UseSwaggerUI(); }
app.MapGet("/health", () => Results.Ok(new { status="ok" }));
app.MapPost("/products", async (AppDbContext db, JsonApiDocument<ProductCreateDto> input) => {
    if (input.Data is null || input.Data.Attributes is null) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Invalid payload"} } });
    var dto=input.Data.Attributes; if (string.IsNullOrWhiteSpace(dto.Name) || dto.Price<=0) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Name and positive price required"} } });
    var p=new Product{ Name=dto.Name!, Price=dto.Price, Description=dto.Description }; db.Products.Add(p); await db.SaveChangesAsync();
    return Results.Created($"/products/{p.Id}", new { data=new{ type="products", id=p.Id.ToString(), attributes=new{ name=p.Name, price=p.Price, description=p.Description } } });
});
app.MapGet("/products/{id:int}", async (AppDbContext db, int id) => {
    var p=await db.Products.FindAsync(id); if(p is null) return Results.NotFound(new { errors=new[]{ new{status="404",title="Not Found",detail="Product not found"} } });
    return Results.Ok(new { data=new{ type="products", id=p.Id.ToString(), attributes=new{ name=p.Name, price=p.Price, description=p.Description } } });
});
app.MapGet("/products", async (AppDbContext db) => {
    var list = await db.Products.Select(p => new { type="products", id=p.Id.ToString(), attributes=new{ name=p.Name, price=p.Price, description=p.Description } }).ToListAsync();
    return Results.Ok(new { data=list });
});
app.Run();
record ProductCreateDto(string? Name, decimal Price, string? Description);
class Product{ public int Id{get;set;} public string Name{get;set;}=default!; public decimal Price{get;set;} public string? Description{get;set;} }
class AppDbContext:DbContext{ public AppDbContext(DbContextOptions<AppDbContext> options):base(options){} public DbSet<Product> Products=>Set<Product>(); }
class JsonApiDocument<T>{ public JsonApiData<T>? Data{get;set;} }
class JsonApiData<T>{ public string? Type{get;set;} public string? Id{get;set;} public T? Attributes{get;set;} }
public partial class Program {}
