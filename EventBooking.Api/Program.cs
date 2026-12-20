using EventBooking.Api.Messaging;
using EventBooking.Api.Endpoints;
using EventBooking.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

builder.Services.AddDbContext<EventBookingDbContext>(
    options => options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly("EventBooking.Api")));

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddScoped<IBookingPublisher, RabbitMqPublisher>();

builder.Services.AddHostedService<OutboxDispatcher>();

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

app.MapEventEndpoints();
app.MapTicketTypeEndpoints();
app.MapBookingEndpoints();

app.Run();


