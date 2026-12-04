using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using OrderManagement.Application;
using OrderManagement.Infrastructure;
using OrderManagement.Domain;
using OrderManagement.Web.Controllers.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (_, field) => $"{field}的格式不正確。");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "請輸入有效的值。");
}).AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<OrderStatus>());
    options.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
    options.JsonSerializerOptions.RespectNullableAnnotations = true;
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSwaggerGen(options =>
    {
        options.SupportNonNullableReferenceTypes();
        options.NonNullableReferenceTypesAsRequired();
        options.SwaggerDoc("v1", new OpenApiInfo { Title = "OrderManagement API", Version = "v1" });
        options.DocInclusionPredicate((name, api) => api.GroupName == name);
    });
}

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
// 本機開發沿用自動遷移；容器部署需明確啟用。
var inContainer = app.Configuration.GetValue<bool>("DOTNET_RUNNING_IN_CONTAINER");
if (app.Configuration.GetValue("Database:ApplyMigrations", !inContainer))
{
    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
        await db.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogError("啟動時套用資料庫 Migration 失敗，錯誤類型為 {ErrorType}。", ex.GetType().Name);
        throw;
    }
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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "OrderManagement API";
        options.SwaggerEndpoint("v1/swagger.json", "OrderManagement API v1");
    });
}

app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api =>
{
    api.UseExceptionHandler(new ExceptionHandlerOptions
    {
        ExceptionHandler = ApiExceptionHandler.WriteAsync,
        AllowStatusCode404Response = true
    });
});

app.UseStaticFiles();
app.MapControllers();
app.MapControllerRoute("default", "{controller=Products}/{action=Index}/{id:int?}");
app.Run();
