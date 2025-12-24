using Frontend.Options;
using Frontend.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

builder.Services.Configure<GatewayOptions>(builder.Configuration.GetSection("Gateway"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GatewayOptions>>().Value);

builder.Services.AddHttpClient<GatewayClient>((sp, http) =>
{
    var opt = sp.GetRequiredService<GatewayOptions>();
    http.BaseAddress = new Uri(opt.BaseUrl.TrimEnd('/') + "/");
    http.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

app.UseStaticFiles();
app.MapRazorPages();

app.Run();
