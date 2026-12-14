using CisCompliance.Core.Abstractions;
using CisCompliance.Core.Classification;
using CisCompliance.Core.Extraction;
using CisCompliance.Infrastructure;
using CisCompliance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

// Summary:
// The app's entry point: registers everything, prepares the database then starts handling requests

var builder = WebApplication.CreateBuilder(args);

// Add/register services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCisComplianceInfrastructure(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddScoped<IClassificationService, ClassificationService>();
builder.Services.AddScoped<IInvoiceExtractionService, InvoiceExtractionService>();

// CORS policy allows the Angular dev app (served at localhost:4200) to call this API (5142) from the browser
// Usually reading responses from a different origin is blocked due to security
const string AngularDevCorsPolicy = "AngularDev";
builder.Services.AddCors(options =>
{
    options.AddPolicy(AngularDevCorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Applies pending migrations and seeds the 8 real POC invoices on first run,
// so a fresh checkout is fully populated with nothing more than `dotnet run`,
// no manual migration step required.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CisComplianceDbContext>();
    await db.Database.MigrateAsync();
    await CisComplianceDbSeeder.SeedIfEmptyAsync(db, scope.ServiceProvider.GetRequiredService<IRulesRepository>());
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors(AngularDevCorsPolicy);
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
