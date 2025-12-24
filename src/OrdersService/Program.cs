using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using OrdersService.Api.Swagger;
using OrdersService.Infrastructure.Consumers;
using OrdersService.Infrastructure.Outbox;
using OrdersService.Infrastructure.Persistence;
using OrdersService.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Orders API", Version = "v1" });
    c.OperationFilter<UserIdHeaderOperationFilter>();
});

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RabbitMqOptions>>().Value);
builder.Services.AddSingleton<RabbitMqTopology>();
builder.Services.AddSingleton<RabbitMqConnectionFactory>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddSingleton<RabbitMqConsumerConnection>();

builder.Services.AddDbContextFactory<OrdersDbContext>(o =>
{
    o.UseNpgsql(builder.Configuration.GetConnectionString("OrdersDb"));
});

builder.Services.AddScoped(sp =>
{
    var factory = sp.GetRequiredService<IDbContextFactory<OrdersDbContext>>();
    return factory.CreateDbContext();
});

builder.Services.AddSingleton<OrdersDbInitializer>();

builder.Services.AddHostedService<OrdersOutboxPublisher>();
builder.Services.AddHostedService<PaymentResultConsumer>();

var app = builder.Build();

await app.Services.GetRequiredService<OrdersDbInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);

app.UseSwagger(c =>
{
    c.RouteTemplate = "swagger/orders/{documentName}/swagger.json";
});
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = "swagger/orders";
    c.SwaggerEndpoint("/swagger/orders/v1/swagger.json", "Orders v1");
});

app.MapControllers();

app.Run();
