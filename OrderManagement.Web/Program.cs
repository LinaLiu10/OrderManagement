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

var connection = builder.Configuration.GetConnectionString("Products");
if (string.IsNullOrWhiteSpace(connection))
{
    throw new InvalidOperationException("請設定 ConnectionStrings:Products。");
}
builder.Services.AddDbContext<ProductDbContext>(options => options.UseNpgsql(connection));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<OrderService>();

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
