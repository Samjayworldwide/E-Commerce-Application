using E_CommerceApplication.WebApi.BackgroundWorkers;
using E_CommerceApplication.WebApi.Extensions;
using E_CommerceApplication.WebApi.Middlewares;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.RegisterDbContext(builder.Configuration);

builder.Services.RegisterRepositories();

builder.Services.RegisterOptions(builder.Configuration);

builder.Services.RegisterServiceBusClient(builder.Configuration);

builder.Services.RegisterServiceBusPublisher();

builder.Services.RegisterServices();

builder.Services.AddExceptionHandler<ExceptionHandlingMiddleware>();

builder.Services.AddHostedService<ServiceBusWorker>();

builder.Services.AddHostedService<DatabaseSeederService>();

builder.Services.AddAuthorization();

builder.Services.RegisterAuthentication(builder.Configuration);

builder.Services.RegisterStackExchangeRedisCache(builder.Configuration);

builder.Services.RegisterHybridCache();

builder.Services.RegisterSwagger();

builder.Services.RegisterHttpClients();

builder.Services.RegisterBlobServiceClient(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseExceptionHandler(_ => { });

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();