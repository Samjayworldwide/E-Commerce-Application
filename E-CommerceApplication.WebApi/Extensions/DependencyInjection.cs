using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using E_CommerceApplication.Application.Implementations;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.EmailInfrastructure.Implementation;
using E_CommerceApplication.Infrastructure.EmailInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.PaystackInfrastructure.Implementation;
using E_CommerceApplication.Infrastructure.PaystackInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.Repositories.Implementation;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Implementation;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;
using E_CommerceApplication.Infrastructure.StorageInfrastructure.Implementation;
using E_CommerceApplication.Infrastructure.StorageInfrastructure.Interface;
using E_CommerceApplication.WebApi.Responses;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Polly;
using Polly.Extensions.Http;
using StackExchange.Redis;

namespace E_CommerceApplication.WebApi.Extensions;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public void RegisterDbContext(IConfiguration configuration)
        {
            services.AddDbContextPool<ApplicationDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        }

        public void RegisterRepositories()
        {
            services.AddScoped<IUserRepository, UserRepository>();

            services.AddScoped<IProductRepository, ProductRepository>();

            services.AddScoped<ICartRepository, CartRepository>();

            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddScoped<IOrderRepository, OrderRepository>();

            services.AddScoped<IPaymentRepository, PaymentRepository>();
        }

        public void RegisterOptions(IConfiguration configuration)
        {
            services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));

            services.Configure<ServiceBusSettings>(configuration.GetSection("ServiceBusSettings"));

            services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"));

            services.Configure<PaystackSettings>(configuration.GetSection("PaystackSettings"));

            services.Configure<BlobStorageSettings>(configuration.GetSection("BlobStorageSettings"));
        }

        public void RegisterServiceBusPublisher()
        {
            services.AddSingleton<IServiceBusPublisher, ServiceBusPublisher>();
        }

        public void RegisterServiceBusClient(IConfiguration configuration)
        {
            services.AddSingleton<ServiceBusClient>(_ =>
                new ServiceBusClient(configuration["ServiceBusSettings:ConnectionString"]));
        }

        public void RegisterBlobServiceClient(IConfiguration configuration)
        {
            services.AddSingleton<BlobServiceClient>(_ =>
                new BlobServiceClient(configuration["BlobStorageSettings:ConnectionString"]));
        }

        public void RegisterServices()
        {
            services.AddScoped<IAuthenticationService, AuthenticationService>();

            services.AddScoped<IEmailService, EmailService>();

            services.AddScoped<ITokenGeneratorService, TokenGeneratorService>();

            services.AddScoped<IProductService, ProductService>();

            services.AddScoped<IHybridCachingService, HybridCachingService>();

            services.AddScoped<ICartService, CartService>();

            services.AddScoped<IOrderService, OrderService>();

            services.AddScoped<IPaymentService, PaymentService>();

            services.AddScoped<IServiceBusProcessorBase, ServiceBusPaymentProcessor>();

            services.AddScoped<IServiceBusProcessorBase, ServiceBusEmailProcessor>();
            
            services.AddScoped<IBlobStorageService, BlobStorageService>();
        }

        public void RegisterHttpClients()
        {
            services.AddHttpClient<IPaystackService, PaystackService>()
                .AddPolicyHandler(GetRetryPolicy());
        }

        public void RegisterAuthentication(IConfiguration configuration)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = configuration["JwtSettings:Issuer"],
                        ValidAudience = configuration["JwtSettings:Audience"],
                        IssuerSigningKey =
                            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JwtSettings:Key"]!))
                    };

                    var apiResponse = ApiResponse<string>.Error("Token is either expired or invalid", [],
                        DateTime.UtcNow.AddHours(1).ToString("yyyy-MM-dd HH:mm:ss"));

                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = async context =>
                        {
                            if (!context.Response.HasStarted)
                            {
                                context.Response.StatusCode = StatusCodes.Status401Unauthorized;

                                context.Response.ContentType = "application/json";

                                await context.Response.WriteAsJsonAsync(apiResponse);
                            }
                        },
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();

                            if (!context.Response.HasStarted)
                            {
                                context.Response.StatusCode = StatusCodes.Status401Unauthorized;

                                context.Response.ContentType = "application/json";

                                await context.Response.WriteAsJsonAsync(apiResponse);
                            }
                        },
                        OnTokenValidated = _ => Task.CompletedTask
                    };
                });
        }

        public void RegisterStackExchangeRedisCache(IConfiguration configuration)
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var configOptions = ConfigurationOptions.Parse(
                    configuration.GetConnectionString("RedisConnection")!);

                configOptions.AbortOnConnectFail = false;
                configOptions.ConnectRetry = 3;
                configOptions.ConnectTimeout = 5000;
                configOptions.SyncTimeout = 5000;
                configOptions.AsyncTimeout = 5000;

                return ConnectionMultiplexer.Connect(configOptions);
            });

            services.AddStackExchangeRedisCache(options =>
            {
                options.ConnectionMultiplexerFactory = () =>
                {
                    var sp = services.BuildServiceProvider();
                    return Task.FromResult(sp.GetRequiredService<IConnectionMultiplexer>());
                };

                options.InstanceName = "myapp-cache-";
            });
        }

        public void RegisterHybridCache()
        {
            services.AddHybridCache(options =>
            {
                options.DefaultEntryOptions = new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(20),
                    LocalCacheExpiration = TimeSpan.FromMinutes(20)
                };
            });
        }

        public void RegisterSwagger()
        {
            services.AddSwaggerGen(options =>
            {
                var openApiSecurityScheme = new OpenApiSecurityScheme
                {
                    Name = "Bearer",
                    Description = "JWT Authorization header using the Bearer scheme.",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT"
                };

                options.AddSecurityDefinition("Bearer", openApiSecurityScheme);

                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            });
        }
    }

    public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg =>
                (int)msg.StatusCode >= 500 || msg.StatusCode == HttpStatusCode.RequestTimeout)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryAttempt, _) =>
                {
                    var responseCode = outcome.Result?.StatusCode.ToString() ?? outcome.Exception?.Message;

                    Console.WriteLine(
                        $"[Paystack Retry] Attempt {retryAttempt} due to {responseCode}. Waiting {timespan.TotalSeconds}s");
                });
    }
}