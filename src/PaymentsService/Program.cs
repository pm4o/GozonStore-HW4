using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PaymentsService.Api.Swagger;
using PaymentsService.Infrastructure.Consumers;
using PaymentsService.Infrastructure.Outbox;
using PaymentsService.Infrastructure.Persistence;
using PaymentsService.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Payments API", Version = "v1" });
    c.OperationFilter<UserIdHeaderOperationFilter>();
});

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RabbitMqOptions>>().Value);
builder.Services.AddSingleton<RabbitMqTopology>();
builder.Services.AddSingleton<RabbitMqConnectionFactory>();
builder.Services.AddSingleton<RabbitMqPublisher>();
builder.Services.AddSingleton<RabbitMqConsumerConnection>();

builder.Services.AddDbContextFactory<PaymentsDbContext>(o =>
{
    o.UseNpgsql(builder.Configuration.GetConnectionString("PaymentsDb"));
});

builder.Services.AddScoped(sp =>
{
    var factory = sp.GetRequiredService<IDbContextFactory<PaymentsDbContext>>();
    return factory.CreateDbContext();
});

builder.Services.AddSingleton<PaymentsDbInitializer>();

builder.Services.AddHostedService<PaymentsOutboxPublisher>();
builder.Services.AddHostedService<OrderCreatedConsumer>();

var app = builder.Build();

await app.Services.GetRequiredService<PaymentsDbInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);

app.UseSwagger(c =>
{
    c.RouteTemplate = "swagger/payments/{documentName}/swagger.json";
});
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = "swagger/payments";
    c.SwaggerEndpoint("/swagger/payments/v1/swagger.json", "Payments v1");
});

app.MapControllers();

app.Run();
