
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(opt => {
    var cs = builder.Configuration.GetConnectionString("Default") ?? "Server=localhost,14334;Database=inventorydb;User Id=sa;Password=Your_strong_password123!;TrustServerCertificate=True;";
    opt.UseSqlServer(cs);
});
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient<ProductsClient>(client => {
    client.Timeout = TimeSpan.FromSeconds(3);
    var baseUrl = builder.Configuration["PRODUCT_SERVICE_BASEURL"] ?? "http://localhost:8080";
    client.BaseAddress = new Uri(baseUrl);
}).AddHttpMessageHandler(() => new ApiKeyHandler(builder.Configuration["PRODUCT_SERVICE_APIKEY"] ?? "local-dev-key"));
var apiKey = builder.Configuration["API_KEY"] ?? "local-dev-key";
var app = builder.Build();
using (var scope = app.Services.CreateScope()){ var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); db.Database.EnsureCreated(); }
app.Use(async (ctx, next) => { if (!ctx.Request.Headers.TryGetValue("X-Api-Key", out var k) || k != apiKey){ ctx.Response.StatusCode=401; await ctx.Response.WriteAsJsonAsync(new { errors=new[]{ new{status="401",title="Unauthorized",detail="Invalid or missing API key"} } }); return;} await next();});
if (app.Environment.IsDevelopment()){ app.UseSwagger(); app.UseSwaggerUI(); }
app.MapGet("/health", () => Results.Ok(new { status="ok" }));
app.MapGet("/inventory/{productId:int}", async (AppDbContext db, int productId) => {
    var inv = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
    var qty = inv?.Quantity ?? 0;
    return Results.Ok(new { data=new{ type="inventory", id=productId.ToString(), attributes=new{ quantity=qty } } });
});
app.MapPut("/inventory/{productId:int}", async (AppDbContext db, int productId, JsonApiDocument<InventoryUpdateDto> input) => {
    if (input.Data is null || input.Data.Attributes is null) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Invalid payload"} } });
    var qty = input.Data.Attributes.Quantity; if (qty < 0) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Quantity cannot be negative"} } });
    var inv = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId);
    if (inv is null) { inv = new InventoryItem{ ProductId=productId, Quantity=qty }; db.InventoryItems.Add(inv); } else inv.Quantity = qty;
    await db.SaveChangesAsync();
    return Results.Ok(new { data=new{ type="inventory", id=productId.ToString(), attributes=new{ quantity=inv.Quantity } } });
});
app.MapPost("/purchase", async (AppDbContext db, ProductsClient products, JsonApiDocument<PurchaseRequestDto> input) => {
    if (input.Data is null || input.Data.Attributes is null) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Invalid payload"} } });
    var req = input.Data.Attributes; if (req.Quantity <= 0) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Quantity must be > 0"} } });
    var product = await products.GetProductAsync(req.ProductId); if (product is null) return Results.NotFound(new { errors=new[]{ new{status="404",title="Not Found",detail="Product not found"} } });
    var inv = await db.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == req.ProductId);
    var available = inv?.Quantity ?? 0; if (available < req.Quantity) return Results.BadRequest(new { errors=new[]{ new{status="400",title="Bad Request",detail="Insufficient inventory"} } });
    inv!.Quantity -= req.Quantity;
    var purchase = new Purchase{ ProductId=req.ProductId, Quantity=req.Quantity, UnitPrice=product.Price, PurchasedAt=DateTime.UtcNow };
    db.Purchases.Add(purchase); await db.SaveChangesAsync();
    return Results.Created($"/purchase/{purchase.Id}", new { data=new{ type="purchase", id=purchase.Id.ToString(), attributes=new{ productId=purchase.ProductId, quantity=purchase.Quantity, unitPrice=purchase.UnitPrice, total=purchase.UnitPrice * purchase.Quantity, purchasedAt=purchase.PurchasedAt } } });
});
app.Run();
record PurchaseRequestDto(int ProductId, int Quantity);
record InventoryUpdateDto(int Quantity);
class InventoryItem{ public int Id{get;set;} public int ProductId{get;set;} public int Quantity{get;set;} }
class Purchase{ public int Id{get;set;} public int ProductId{get;set;} public int Quantity{get;set;} public decimal UnitPrice{get;set;} public DateTime PurchasedAt{get;set;} }
class AppDbContext:DbContext{ public AppDbContext(DbContextOptions<AppDbContext> options):base(options){} public DbSet<InventoryItem> InventoryItems=>Set<InventoryItem>(); public DbSet<Purchase> Purchases=>Set<Purchase>(); }
class ApiKeyHandler:DelegatingHandler{ private readonly string _apiKey; public ApiKeyHandler(string apiKey)=>_apiKey=apiKey; protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct){ r.Headers.Add("X-Api-Key", _apiKey); HttpResponseMessage? resp=null; var delay=200; for(int i=0;i<3;i++){ try{ resp=await base.SendAsync(r, ct); if((int)resp.StatusCode>=500){ await Task.Delay(delay, ct); delay*=2; continue;} break; } catch(TaskCanceledException) when(!ct.IsCancellationRequested){ await Task.Delay(delay, ct); delay*=2; } } return resp!; } }
class ProductsClient{ private readonly HttpClient _http; public ProductsClient(HttpClient http){ _http=http; } public async Task<ProductDto?> GetProductAsync(int id, CancellationToken ct=default){ var req=new HttpRequestMessage(HttpMethod.Get, $"/products/{id}"); req.Headers.Accept.Clear(); req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.api+json")); var resp=await _http.SendAsync(req, ct); if(resp.StatusCode==HttpStatusCode.NotFound) return null; resp.EnsureSuccessStatusCode(); using var s=await resp.Content.ReadAsStreamAsync(ct); var doc=await JsonSerializer.DeserializeAsync<JsonApiDocument<ProductWrapper>>(s, new JsonSerializerOptions{ PropertyNameCaseInsensitive=true }, ct); return doc?.Data?.Attributes; } }
class ProductWrapper{ public string? Id{get;set;} public ProductDto? Attributes{get;set;} }
class ProductDto{ public string? Name{get;set;} public decimal Price{get;set;} public string? Description{get;set;} }
class JsonApiDocument<T>{ public JsonApiData<T>? Data{get;set;} }
class JsonApiData<T>{ public string? Type{get;set;} public string? Id{get;set;} public T? Attributes{get;set;} }
public partial class Program {}
