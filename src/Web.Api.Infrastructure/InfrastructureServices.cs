using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;
using System;
using Web.Api.Core.Interfaces.Gateways.Repositories;
using Web.Api.Core.Interfaces.Services;
using Web.Api.Infrastructure.Auth;
using Web.Api.Infrastructure.Data;
using Web.Api.Infrastructure.Data.Repositories;
using Web.Api.Infrastructure.Email;
using Web.Api.Infrastructure.Identity;
using Web.Api.Infrastructure.Interfaces;
namespace Microsoft.Extensions.DependencyInjection;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection service, IConfiguration configuration, IWebHostEnvironment env, bool isIntegrationTest = false)
    {
        // Real emails only in Staging and Production. Everywhere else nothing is sent (and integration tests replace IEmail with a mock).
        if (env.IsStaging() || env.IsProduction())
            service.AddScoped<IEmail, EmailHelper>();
        else
            service.AddScoped<IEmail, SuppressedEmail>();
        service.AddScoped<ICacheRepository, CacheRepository>()
                .AddScoped<IUserRepository, UserRepository>()
                .AddSingleton<IJwtFactory, JwtFactory>()
                .AddSingleton<IJwtTokenHandler, JwtTokenHandler>()
                .AddSingleton<ITokenFactory, TokenFactory>()
                .AddSingleton<IJwtTokenValidator, JwtTokenValidator>()
                .AddScoped<SignInManager<AppUser>>();
        service.AddDbContextPool<AppIdentityDbContext>(options =>
        {
            options.UseNpgsql(configuration.GetConnectionString("Default"), o => o.MigrationsAssembly("Web.Api.Infrastructure"));
            options.ConfigureWarnings(w => w.Throw(RelationalEventId.MultipleCollectionIncludeWarning));
            if (isIntegrationTest)
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        }).AddDbContextPool<AppDbContext>(options =>
        {
            options.UseNpgsql(configuration.GetConnectionString("Default"), o => o.MigrationsAssembly("Web.Api.Infrastructure"));
            options.ConfigureWarnings(w => w.Throw(RelationalEventId.MultipleCollectionIncludeWarning));
            if (isIntegrationTest)
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });
        service.AddTransient<CustomEmailConfirmationTokenProvider<AppUser>>();
        if (!isIntegrationTest && !env.IsDevelopment()) // XXX: Temporary fix until https://github.com/dotnet/aspnetcore/issues/54698 is fixed
        {
            service.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration["RedisCache:Connection"];
                options.InstanceName = configuration["RedisCache:InstanceName"];
            });
            // https://learn.microsoft.com/en-us/aspnet/core/performance/caching/output?view=aspnetcore-10.0
            // https://stackexchange.github.io/StackExchange.Redis/Configuration.html
            service.AddStackExchangeRedisOutputCache(options =>
            {
                options.Configuration = configuration["RedisCache:Connection"];
                options.InstanceName = configuration["RedisCache:InstanceName"];
            });
            service.AddSingleton<IConnectionMultiplexer>(sp =>
                 ConnectionMultiplexer.Connect(new ConfigurationOptions
                 {
                     EndPoints = { configuration["RedisCache:Connection"] },
                     AbortOnConnectFail = false // https://github.com/dotnet/aspnetcore/issues/64721
                 }));
            var redis = ConnectionMultiplexer.Connect(new ConfigurationOptions
            {
                EndPoints = { configuration["RedisCache:Connection"] },
                AbortOnConnectFail = false // https://github.com/dotnet/aspnetcore/issues/64721
            });
            service.AddDataProtection().PersistKeysToStackExchangeRedis(redis, "AspNetCoreWebApi");
        }
        else
        {
            service.AddDistributedMemoryCache();
            service.AddDataProtection();
        }
        return service;
    }
}