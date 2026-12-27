using Catalog.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddDbContext<CatalogDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Catalog")));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => options.IncludeErrorDetails = false);
builder.Services.AddAuthorization();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCatalogSwagger();
}

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDb>();
    var created = await db.Database.EnsureCreatedAsync();
    if (created && app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("SeedDemo"))
    {
        await DemoProducts.SeedAsync(db);
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/api/editor", () => Results.NoContent())
    .RequireAuthorization(policy => policy.RequireRole("editor"))
    .ExcludeFromDescription();
app.MapControllers();
app.Run();

public partial class Program;
