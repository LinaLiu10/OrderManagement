using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application;
using OrderManagement.Infrastructure;
using OrderManagement.Web.Controllers;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<ProductNotFoundFilter>();
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (_, field) => $"{field}的格式不正確。");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "請輸入有效的值。");
});

var connection = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Products"));
connection.DataSource = Path.GetFullPath(connection.DataSource, builder.Environment.ContentRootPath);
builder.Services.AddDbContext<ProductDbContext>(options => options.UseSqlite(connection.ToString()));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ProductService>();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
    await db.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(handler => handler.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync("系統暫時無法處理請求，請稍後再試。");
    }));
}

app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Products}/{action=Index}/{id:int?}");
app.Run();
