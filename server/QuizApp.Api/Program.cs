using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// EF Core + SQLite — persistence for quiz data.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Swagger/OpenAPI for API exploration during development.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Ensure the SQLite database exists on startup.
// Swap for EF migrations (`dotnet ef database update`) once the model grows.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.MapGet("/", () => Results.Json(new { app = "QuizAppRC1 API", status = "running" }))
   .WithOpenApi();

app.Run();

// Exposes the implicit Program class to test projects (WebApplicationFactory pattern).
public partial class Program;
