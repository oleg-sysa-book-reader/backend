using AngleSharp;
using AutoMapper;
using Azure.Identity;
using BookReader.AILearningProcessor.Abstract;
using BookReader.AILearningProcessor.Consumers;
using BookReader.AILearningProcessor.Services;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.AI;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Business;
using BookReader.Core.Models;
using BookReader.Core.Models.ConfigurationOptions;
using BookReader.Infrastructure.Persistence;
using BookReader.Infrastructure.Repositories;
using BookReader.Infrastructure.Services;
using BookReader.Infrastructure.Services.Translations;
using BookReader.Infrastructure.Services.Translations.Providers;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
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
                configuration.ReadFrom.Configuration(context.Configuration);

                if (!context.HostingEnvironment.IsDevelopment())
                {
                    configuration.WriteTo.ApplicationInsights(
                        context.Configuration["ApplicationInsights:ConnectionString"],
                        TelemetryConverter.Traces);
                }
            });
            var connectionString = builder.Configuration.GetConnectionString("DatabaseConnection");
            builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

            builder.Services.AddMemoryCache();
            builder.Services.AddScoped<ICacheService, MemoryCacheService>();
            builder.Services.AddScoped<ITranslationService, TranslationService>();
            builder.Services.AddScoped<ILearningRepository, LearningRepository>();
            builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
            builder.Services.AddScoped<IWordMeaningRepository, WordMeaningRepository>();
            builder.Services.AddScoped<IPromptProvider, PromptProvider>();
            builder.Services.AddAutoMapper(cfg => { }, typeof(EntityModelsMappingProfile).Assembly);
            builder.Services.AddHttpClient<IAIProvider, GroqAIProvider>();
            builder.Services.AddScoped<ITranslationProvider, DeeplProvider>();
            builder.Services.Configure<TranslationOptions>(builder.Configuration.GetSection("AIIntegration"));
            builder.Services.AddScoped<ITranslationProviderConfiguration, TranslationProviderConfiguration>();
            builder.Services.AddScoped<IAiLearningService, AiLearningService>();

            if (builder.Configuration.GetValue<bool>("Messaging:Enabled"))
            {
                builder.Services.AddMassTransit(x =>
                {
                    x.AddConsumer<AiLearningConsumer, AiLearningConsumerDefinition>();

                    if (builder.Configuration.GetValue<bool>("Messaging:ServiceBusEnabled"))
                    {
                        x.UsingAzureServiceBus((context, cfg) =>
                        {
                            cfg.Host(builder.Configuration["ServiceBus:ConnectionString"]);

                            cfg.ReceiveEndpoint("ai-learning-processing", e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<AiLearningConsumer>(context);
                            });
                        });
                    }
                    else
                    {
                        x.UsingRabbitMq((context, cfg) =>
                        {
                            cfg.Host("localhost", "/", h =>
                            {
                                h.Username("guest");
                                h.Password("guest");
                            });

                            cfg.ConfigureEndpoints(context);
                        });
                    }
                });
            }


            var host = builder.Build();
            host.MapGet("/health", () => Results.Ok("AiLearningProcessor is running"));
            host.Run();
        }
    }
}
