using System.Diagnostics;
using ConsumerApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults (includes OpenTelemetry)
builder.AddServiceDefaults();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add memory cache
builder.Services.AddMemoryCache();

// Register cache service
builder.Services.AddSingleton<DataCacheService>();

// Register ActivitySource for custom telemetry
builder.Services.AddSingleton(new ActivitySource("ConsumerApi"));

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

app.Run();
