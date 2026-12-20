using Azure.Identity;
using BookReader.AILearningProcessor.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Serilog;

namespace BookReader.AILearningProcessor
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddHttpContextAccessor();
            if (!builder.Environment.IsDevelopment())
            {
                var keyVaultUrl = new Uri(
                    builder.Configuration["KeyVault:Url"]!);

                builder.Configuration.AddAzureKeyVault(
                    keyVaultUrl,
                    new DefaultAzureCredential());
            }
            builder.Host.UseSerilog((context, services, configuration) =>
            {
                configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .Enrich.WithProperty("Service", "BookReader.AILearningProcessor")
                    .Enrich.FromLogContext();

                if (!context.HostingEnvironment.IsDevelopment())
                {
                    configuration.WriteTo.ApplicationInsights(
                        context.Configuration["ApplicationInsights:ConnectionString"],
                        TelemetryConverter.Traces);
                    builder.Services.AddApplicationInsightsTelemetry(options =>
                    {
                        options.ConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
                    });
                }
            });
            AiServiceCollectionExtensions.ResolveDependencies(builder.Services, builder.Configuration);
            var host = builder.Build();
            host.MapGet("/health", () => Results.Ok("AiLearningProcessor is running"));
            host.Run();
        }
    }
}
