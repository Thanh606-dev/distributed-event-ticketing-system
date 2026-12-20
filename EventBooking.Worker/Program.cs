using EventBooking.Api.Data;
using EventBooking.Worker;
using EventBooking.Worker.Services;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

builder.Services.AddDbContext<EventBookingDbContext>(
    options => options.UseSqlServer(connectionString));

builder.Services.AddScoped<BookingProcessor>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
