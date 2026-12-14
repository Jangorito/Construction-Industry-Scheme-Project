using CisCompliance.Core.Abstractions;
using CisCompliance.Infrastructure.OpenAi;
using CisCompliance.Infrastructure.Persistence;
using CisCompliance.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace CisCompliance.Infrastructure;

// Summary:
// Infrastructure's "recipe book" entries for dependency injection. Called once
//  from Program.cs.
// Parameters:
// - services = the DI container to add to
// - configuration = merged settings (appsettings.json + user-secrets + env vars)
// - contentRootPath =  the API's folder, used to turn relative rules paths into
//   full paths.

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddCisComplianceInfrastructure(
        this IServiceCollection services, IConfiguration configuration, string contentRootPath)
    {
        // Fill OpenAiOptions with details from the OpenAI section of appsettings
        services.Configure<OpenAiOptions>(configuration.GetSection("OpenAI"));
        // Fills RulesRepositoryOptions with the Rules section of appsettings &
        //  resolves the full paths 
        services.Configure<RulesRepositoryOptions>(options =>
        {
            configuration.GetSection("Rules").Bind(options);
            // Rules:* in appsettings.json holds paths relative to the Api
            // project's output folder (e.g. "Data/cis_rules.md"); resolved
            // to absolute here so FileRulesRepository never has to guess
            // the current working directory.
            options.RulesMarkdownPath = Path.Combine(contentRootPath, options.RulesMarkdownPath);
            options.RulesIndexPath = Path.Combine(contentRootPath, options.RulesIndexPath);
        });

        // Sets up ChatClient by checking for non-null key then builds the ONE ChatClient
        //  shared between the Classification and Extraction clients
        services.AddSingleton(sp =>
        {
            var openAi = sp.GetRequiredService<IOptions<OpenAiOptions>>().Value;
            if (string.IsNullOrWhiteSpace(openAi.ApiKey))
            {
                throw new InvalidOperationException(
                    "OpenAI:ApiKey is not configured. Set it via 'dotnet user-secrets set \"OpenAI:ApiKey\" \"<key>\"' " +
                    "in Development, or the OPENAI__ApiKey environment variable elsewhere.");
            }

            return new ChatClient(openAi.Model, openAi.ApiKey);
        });

        // Binding interfaces to real classes
        services.AddSingleton<IClassificationModelClient, OpenAiClassificationModelClient>();
        services.AddSingleton<IExtractionModelClient, OpenAiExtractionModelClient>();
        services.AddSingleton<IRulesRepository, FileRulesRepository>();

        // Reads the connection string & registers the DbContext pointed at SQL Server.
        var connectionString = configuration.GetConnectionString("CisComplianceDb")
            ?? throw new InvalidOperationException("ConnectionStrings:CisComplianceDb is not configured.");
        services.AddDbContext<CisComplianceDbContext>(options => options.UseSqlServer(connectionString));
        // DbContext Scoped so that it uses a fresh object for each HTTP request, intuitive as you need a fresh
        //  version of database to refer and make changes to (change tracking)
        services.AddScoped<IInvoiceRepository, EfInvoiceRepository>();

        return services;
    }
}
