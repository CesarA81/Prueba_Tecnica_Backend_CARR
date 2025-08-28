
using Microsoft.AspNetCore.Mvc.Testing;
public class InventoryHealthTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public InventoryHealthTests(WebApplicationFactory<Program> factory){ _factory = factory.WithWebHostBuilder(builder => {}); }
    [Fact] public async Task Health_Returns_Ok(){ var client=_factory.CreateClient(); client.DefaultRequestHeaders.Add("X-Api-Key","local-dev-key"); var resp=await client.GetAsync("/health"); resp.IsSuccessStatusCode.Should().BeTrue(); }
}
