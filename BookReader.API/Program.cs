using System.Text;
using System.Text.Json.Serialization;
using Azure.Identity;
using BookReader.API.Consumers;
using BookReader.API.Middleware;
using BookReader.Core.Constants;
using BookReader.Infrastructure.DependencyInjection;
using MassTransit;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;


namespace BookReader.API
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

                builder.Services.AddApplicationInsightsTelemetry(options =>
                {
                    options.ConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
                });
            }
            builder.Host.UseSerilog((context, services, configuration) =>
            {
                configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .Enrich.WithProperty("Service", "BookReader.API")
                    .Enrich.FromLogContext();

                if (!context.HostingEnvironment.IsDevelopment())
                {
                    configuration.WriteTo.ApplicationInsights(
                        context.Configuration["ApplicationInsights:ConnectionString"],
                        TelemetryConverter.Traces);
                }
            });

            builder.Services
                .ResolveDependencies(builder.Configuration)
                .AddInfrastructureServices(builder.Configuration);

            if (builder.Configuration.GetValue<bool>("Messaging:Enabled"))
            {
                builder.Services.AddMassTransit(x =>
                {
                    x.AddConsumer<LearningDataNotificationConsumer, LearningDataNotificationConsumerDefinition>();
                    x.AddConsumer<LearningWordNotificationConsumer, LearningWordNotificationConsumerDefinition>();
                    if (builder.Configuration.GetValue<bool>("Messaging:ServiceBusEnabled"))
                    {
                        x.UsingAzureServiceBus((context, cfg) =>
                        {
                            cfg.Host(builder.Configuration["ServiceBus:ConnectionString"]);
                            cfg.ReceiveEndpoint(QueueNames.API_IMPORT_LEARNING_DATA_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumer<LearningDataNotificationConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.API_LEARNING_WORD_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumer<LearningWordNotificationConsumer>(context);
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
                            cfg.ReceiveEndpoint(QueueNames.API_IMPORT_LEARNING_DATA_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumer<LearningDataNotificationConsumer>(context);
                            });
                            cfg.ReceiveEndpoint(QueueNames.API_LEARNING_WORD_NOTIFICATION, e =>
                            {
                                e.ConfigureConsumer<LearningWordNotificationConsumer>(context);
                            });
                        });
                    }
                });
            }

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("front", policy =>
                {
                    policy.WithOrigins(
                        "http://localhost:5173",
                        "https://green-island-05796e403.7.azurestaticapps.net",
                        "https://www.bookly.world",
                        "https://bookly.world")
                    .AllowCredentials()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders("X-Correlation-ID");
                });
            });
            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                })
                .AddCookie()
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
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!))
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            context.Token = context.Request.Cookies["access_token"];
                            return Task.CompletedTask;
                        }
                    };
                }).AddGoogle(options =>
                {
                    options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
                    options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
                });

            builder.Services.AddAuthorization();
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter JWT token"
                });

                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", document)] =
                            []
                    });
            });
            try
            {
                var app = builder.Build();
                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }

                app.UseHttpsRedirection();
                app.UseCors("front");
                app.UseMiddleware<CorrelationIdMiddleware>();
                app.UseAuthentication();
                app.UseAuthorization();
                app.MapControllers();

                app.Run();
            }
            catch (Exception e)
            {
                Log.Fatal(e, "Application terminated unexpectedly");
                throw;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
