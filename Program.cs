


 using Microsoft.EntityFrameworkCore;
 using EcomerceAPI.Data;
 using EcomerceAPI.models;
 using System.Text.Json.Serialization;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<EcommerceContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));




// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Configurar JSON para evitar el error de ciclos infinitos (Object Cycle)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// Habilitar CORS para aceptar peticiones desde Angular
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularFrontend",
        policy =>
        {
            policy.WithOrigins("http://localhost:4200") // El puerto por defecto de Angular
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Aplicar la política de CORS
app.UseCors("AllowAngularFrontend");

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");



// endpoints para categorias 
app.MapGet("/api/categories", async (EcommerceContext db) => {
    return await db.Categories.ToListAsync();
})
.WithName("GetCategories");

app.MapPost("/api/categories", async (Category category, EcommerceContext db) => {
    db.Categories.Add(category);
    await db.SaveChangesAsync();
    return Results.Created($"/api/categories/{category.Id}", category);
})
.WithName("CreateCategory");

// Endpoints para productos 
app.MapGet("/api/products", async (EcommerceContext db) => {
     // Proyección para evitar el ciclo infinito Category -> Products -> Category
     return await db.Products
         .Include(p => p.Category)
         .Select(p => new {
             p.Id,
             p.Name,
             p.Description,
             p.Price,
             p.Stock,
             p.ImageUrl,
             p.CategoryId,
             Category = p.Category == null ? null : new {
                 p.Category.Id,
                 p.Category.Name,
                 p.Category.Description
             }
         })
         .ToListAsync();
})
.WithName("GetProducts");

app.MapPost("/api/products", async (Product product, EcommerceContext db) => {
    db.Products.Add(product);
    await db.SaveChangesAsync();
    return Results.Created($"/api/products/{product.Id}", product);
})
.WithName("CreateProduct");


// --- DATA SEEDING (Autollenado de la base de datos) ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EcommerceContext>();
    db.Database.EnsureCreated();
    
    if (!db.Categories.Any())
    {
        var catElectronica = new Category { Name = "Electrónica", Description = "Gadgets y computadoras" };
        var catRopa = new Category { Name = "Ropa Urbana", Description = "Moda y accesorios" };
        
        db.Categories.AddRange(catElectronica, catRopa);
        db.SaveChanges();

        db.Products.AddRange(
            new Product { Name = "Laptop UltraBook 15\"", Description = "Potente laptop para desarrollo.", Price = 1250.50m, Stock = 15, ImageUrl = "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?w=800&q=80", CategoryId = catElectronica.Id },
            new Product { Name = "Auriculares Inalámbricos Pro", Description = "Cancelación de ruido extrema.", Price = 299.99m, Stock = 50, ImageUrl = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=500&q=80", CategoryId = catElectronica.Id },
            new Product { Name = "Camiseta Minimalista", Description = "Algodón 100% orgánico.", Price = 25.00m, Stock = 100, ImageUrl = "https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?w=500&q=80", CategoryId = catRopa.Id }
        );
        db.SaveChanges();
    }
}

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
