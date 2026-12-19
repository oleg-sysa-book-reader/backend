using BookReader.AILearningProcessor.Abstract;
using BookReader.AILearningProcessor.Consumers;
using BookReader.AILearningProcessor.Services;
using BookReader.Core.Abstract.Events;
using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using BookReader.Core.Abstract.Services.AI;
using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Business;
using BookReader.Core.Constants;
using BookReader.Core.Models;
using BookReader.Core.Models.ConfigurationOptions;
using BookReader.Infrastructure.Persistence;
using BookReader.Infrastructure.Repositories;
using BookReader.Infrastructure.Services;
using BookReader.Infrastructure.Services.Messaging;
using BookReader.Infrastructure.Services.Translations;
using BookReader.Infrastructure.Services.Translations.Providers;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Polly;

namespace BookReader.AILearningProcessor.DependencyInjection
{
    public static class AiServiceCollectionExtensions
    {
        public static IServiceCollection ResolveDependencies(this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DatabaseConnection");
            services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

            services.AddMemoryCache();
            services.AddScoped<IEventPublisher, MassTransitEventPublisher>();
            services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
            services.AddScoped<ICacheService, MemoryCacheService>();
            services.AddScoped<IExcelService, ExcelService>();
            services.AddScoped<IStorageService, AzureStorageService>();
            services.AddScoped<ITranslationService, TranslationService>();
            services.AddScoped<ILearningRepository, LearningRepository>();
            services.AddScoped<ITranslationRepository, TranslationRepository>();
            services.AddScoped<IWordMeaningRepository, WordMeaningRepository>();
            services.AddScoped<IPromptProvider, PromptProvider>();
            services.AddAutoMapper(cfg => { }, typeof(EntityModelsMappingProfile).Assembly);

            services.AddAiProvider();
            services.AddTransport(configuration);

            services.AddScoped<ITranslationProvider, DeeplProvider>();
            services.Configure<TranslationOptions>(configuration.GetSection("AIIntegration"));
            services.AddScoped<ITranslationProviderConfiguration, TranslationProviderConfiguration>();
            services.AddScoped<IAiLearningService, AiLearningService>();
            services.Configure<AzureStorageOptions>(configuration.GetSection("AzureStorage"));
            return services;
        }

        public static IServiceCollection AddAiProvider(this IServiceCollection services)
        {
            services.AddHttpClient<IAIProvider, GroqAIProvider>(client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
                .AddStandardResilienceHandler(options =>
                {
                    options.Retry.MaxRetryAttempts = 6;
                    options.Retry.Delay = TimeSpan.FromSeconds(2);
                    options.Retry.BackoffType = DelayBackoffType.Exponential;
                    options.Retry.UseJitter = true;
                    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
                    options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(4);
                    options.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(2);
                });
            return services;
        }

        public static IServiceCollection AddTransport(this IServiceCollection services,
            IConfiguration configuration)
        {
            if (configuration.GetValue<bool>("Messaging:Enabled"))
            {
                services.AddMassTransit(x =>
                {
                    x.AddConsumer<AiLearningConsumer, AiLearningConsumerDefinition>();
                    x.AddConsumer<AiImportWordsConsumer, AiImportWordsConsumerDefinition>();

                    if (configuration.GetValue<bool>("Messaging:ServiceBusEnabled"))
                    {
                        x.UsingAzureServiceBus((context, cfg) =>
                        {
                            cfg.Host(configuration["ServiceBus:ConnectionString"]);

                            cfg.ReceiveEndpoint(QueueNames.AI_LEARNING_PROCESSING, e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<AiLearningConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.IMPORT_LEARNING_WORDS, e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<AiImportWordsConsumer>(context);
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
            return services;
        }
    }
}
