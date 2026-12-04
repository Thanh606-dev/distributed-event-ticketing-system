
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(
        builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "EventBooking.Gateway",
    status = "Online"
}));

app.MapHealthChecks("/health");

app.MapReverseProxy();

app.Run();
