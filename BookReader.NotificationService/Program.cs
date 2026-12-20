using System.Security.Claims;
using System.Text;
using Azure.Identity;
using BookReader.Core.Constants;
using BookReader.NotificationService.Abstract;
using BookReader.NotificationService.Consumers;
using BookReader.NotificationService.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

namespace BookReader.NotificationService
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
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
                    .Enrich.WithProperty("Service", "BookReader.NotificationService")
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
            builder.Services.AddSingleton<INotificationManager, NotificationManager>();
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
                .AddJwtBearer(options =>
                {
                    var jwt = builder.Configuration.GetSection("Jwt");

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,

                        ValidIssuer = jwt["Issuer"],
                        ValidAudience = jwt["Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwt["Key"]!))
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            context.Token = context.Request.Cookies["access_token"];
                            return Task.CompletedTask;
                        }
                    };
                });

            builder.Services.AddAuthorization();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("front", policy =>
                {
                    policy.WithOrigins(
                       "http://localhost:5173",
                       "https://green-island-05796e403.7.azurestaticapps.net",
                       "https://www.bookly.world",
                       "https://bookly.world")
                   .AllowAnyHeader()
                   .AllowAnyMethod()
                   .AllowCredentials();
                });
            });
            if (builder.Configuration.GetValue<bool>("Messaging:Enabled"))
            {
                builder.Services.AddMassTransit(x =>
                {
                    x.AddConsumer<BookNotificationConsumer>();
                    x.AddConsumer<LearningDataGenerationConsumer>();
                    x.AddConsumer<ImportLearningDataConsumer>();

                    if (builder.Configuration.GetValue<bool>("Messaging:ServiceBusEnabled"))
                    {
                        x.UsingAzureServiceBus((context, cfg) =>
                        {
                            cfg.Host(builder.Configuration["ServiceBus:ConnectionString"]);
                            cfg.ReceiveEndpoint(QueueNames.BOOK_NOTIFICATIONS, e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<BookNotificationConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.LEARNING_DATA_GENERATION_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<LearningDataGenerationConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.IMPORT_LEARNING_DATA_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumer<ImportLearningDataConsumer>(context);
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

                            cfg.ReceiveEndpoint(QueueNames.BOOK_NOTIFICATIONS, e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<BookNotificationConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.LEARNING_DATA_GENERATION_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumeTopology = false;
                                e.ConfigureConsumer<LearningDataGenerationConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.IMPORT_LEARNING_DATA_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumer<ImportLearningDataConsumer>(context);
                            });
                        });
                    }
                });
            }
            var app = builder.Build();
            app.UseCors("front");
            app.UseAuthorization();
            app.MapGet("/health", () => Results.Ok("BookNotificationsService is running"));
            app.MapGet("/api/notifications/stream", async (HttpContext context,
                INotificationManager connectionManager,
                ILogger<Program> logger) =>
            {
                var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);

                if (userIdClaim == null)
                {
                    return Results.Unauthorized();
                }

                var userId = int.Parse(userIdClaim.Value);
                context.Response.ContentType = "text/event-stream";
                context.Response.Headers.CacheControl = "no-cache";
                connectionManager.Add(userId, context.Response);
                try
                {
                    await context.Response.Body.FlushAsync();
                    while (!context.RequestAborted.IsCancellationRequested)
                    {
                        await Task.Delay(
                            TimeSpan.FromSeconds(20),
                            context.RequestAborted);

                        await context.Response.WriteAsync(
                            ": heartbeat\n\n",
                            context.RequestAborted);

                        await context.Response.Body.FlushAsync(
                            context.RequestAborted);
                    }
                    //await Task.Delay(
                    //    Timeout.Infinite,
                    //    context.RequestAborted);
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    logger.LogInformation("SSE disconnected. UserId: {UserId}, Aborted: {Aborted}",
                        userId,
                        context.RequestAborted.IsCancellationRequested);
                    connectionManager.Remove(userId, context.Response);
                }

                return Results.Empty;
            }).RequireAuthorization();
            app.Run();
        }
    }
}
