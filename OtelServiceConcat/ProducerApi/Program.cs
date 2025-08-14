using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ProducerApi.Data;
using ProducerApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults (includes OpenTelemetry)
builder.AddServiceDefaults();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure Entity Framework with PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("appdb");
    options.UseNpgsql(connectionString);
});

// Configure HttpClient for Consumer API
builder.Services.AddHttpClient("ConsumerApi", client =>
{
    var consumerApiUrl = builder.Configuration.GetConnectionString("consumerapi");
    if (!string.IsNullOrEmpty(consumerApiUrl))
    {
        client.BaseAddress = new Uri(consumerApiUrl);
    }
});

// Register background service for data transfer
builder.Services.AddHostedService<DataTransferService>();

// Register ActivitySource for custom telemetry
builder.Services.AddSingleton(new ActivitySource("ProducerApi"));

var app = builder.Build();

// Configure the HTTP request pipeline
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await dbContext.Database.EnsureCreatedAsync();
        app.Logger.LogInformation("Database ensured created");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Error creating database");
    }
}

app.Run();
