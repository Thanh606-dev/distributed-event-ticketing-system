
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", () => Results.Ok(new
{
    service = "EventBooking.Api",
    message = "EventBooking API is running",
    status = "Online"
}));

app.MapGet("/api/instance", () => Results.Ok(new
{
    service = "EventBooking.Api",
    instance = Environment.MachineName,
    processId = Environment.ProcessId,
    timestamp = DateTimeOffset.UtcNow
}));

app.MapHealthChecks("/health");

app.Run();
