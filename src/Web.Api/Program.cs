global using FluentValidation.AspNetCore;
global using MediatR;
global using Microsoft.AspNetCore.Antiforgery;
global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.CookiePolicy;
global using Microsoft.AspNetCore.Diagnostics;
global using Microsoft.AspNetCore.Diagnostics.HealthChecks;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Http.Connections;
global using Microsoft.AspNetCore.HttpOverrides;
global using Microsoft.AspNetCore.Identity;
global using Microsoft.AspNetCore.SignalR;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Diagnostics.HealthChecks;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.IdentityModel.Tokens;
global using Serilog;
global using Serilog.Extensions;
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Net;
global using System.Text;
global using System.Threading;
global using System.Threading.Tasks;
using Elastic.CommonSchema.Serilog;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Text.Json;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Server;
using Web.Api;
using Web.Api.Behaviours;
using Web.Api.Commands;
using Web.Api.Core.Configuration;
using Web.Api.Core.Policies;
using Web.Api.Extensions;
using Web.Api.HealthChecks;
using Microsoft.AspNetCore.Authorization;
using Web.Api.Authorization;
using Web.Api.Helpers;
using Web.Api.Hubs;
using Web.Api.Infrastructure;
using Web.Api.Infrastructure.Auth;
using Web.Api.Infrastructure.Data;
using Web.Api.Infrastructure.Data.Mapping;
using Web.Api.Infrastructure.Email;
using Web.Api.Infrastructure.Helpers;
using Web.Api.Infrastructure.Identity;
using Web.Api.Models.Logging;
using Web.Api.Models.Response;
using Web.Api.Presenters.Grpc;
using Web.Api.Services;
using Web.Api.MCPServer;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new EcsTextFormatter())
    .CreateBootstrapLogger();
try
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        ApplicationName = typeof(Program).Assembly.GetName().Name,
        ContentRootPath = Path.GetFullPath(Directory.GetCurrentDirectory()),
        WebRootPath = "wwwroot",
        Args = args
    });
    IWebHostEnvironment env = builder.Environment;
    Log.Information($"Environment: {env.EnvironmentName}");
    bool _isIntegrationTests = !string.IsNullOrEmpty(env.EnvironmentName) && env.EnvironmentName.Equals("IntegrationTests");
    builder.Configuration.SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", false, true)
                    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", true, true)
                    .AddJsonFile("appsettings.postgresql.json", true, true)
                    .AddJsonFile("appsettings.email.json", true, true)
                    .AddEnvironmentVariables()
                    .AddCommandLine(args);
    /* https://www.elastic.co/docs/reference/ecs/logging/dotnet/serilog-formatter
     * https://www.nuget.org/packages/Serilog.Enrichers.HttpContext
     * https://github.com/elastic/ecs-dotnet
     * https://github.com/serilog/serilog/wiki/configuration-basics
     * https://github.com/denis-peshkov/Serilog.Enrichers.HttpContext/blob/master/sample/SampleWebApp/Program.cs
     * https://github.com/serilog/serilog-aspnetcore/issues/251
     */
    builder.Host.UseSerilog((ctx, svc, config) =>
    {
        config.ReadFrom.Configuration(ctx.Configuration).ReadFrom.Services(svc).Enrich.FromLogContext();
    }, preserveStaticLogger: true);
    int originalMinWorker, originalMinIOC;
    int minWorker = 1000;
    string? strMinWorkerThreads = Environment.GetEnvironmentVariable("COMPlus_ThreadPool_ForceMinWorkerThreads");
    if (!string.IsNullOrEmpty(strMinWorkerThreads) && Int32.TryParse(strMinWorkerThreads, out int minWorkerThreads))
        minWorker = minWorkerThreads;
    // Get the current settings.
    ThreadPool.GetMinThreads(out originalMinWorker, out originalMinIOC);
    /* Change the minimum number of worker threads to four, but
    * keep the old setting for minimum asynchronous I/O 
    * completion threads.
    */
    if (ThreadPool.SetMinThreads(minWorker, originalMinIOC))
        // The minimum number of threads was set successfully.
        Log.Information($"Using {minWorker} threads");
    else
        // The minimum number of threads was not changed.
        Log.Error($"Failed to set {minWorker} threads. Using original {originalMinWorker} threads");
    string? pathBase = Environment.GetEnvironmentVariable("PATH_BASE");
    Log.Information($"Using PathBase: {pathBase}");
    // Add services to the container.
    // Ensure that we make the HttpContextAccessor resolvable through the configuration
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddRazorPages();
    builder.Services.AddOptions();
    // https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration
    builder.Services.Configure<CookiePolicyOptions>(options =>
                {
                    // This lambda determines whether user consent for non-essential cookies is needed for a given request.
                    options.CheckConsentNeeded = context => true;
                    options.ConsentCookieValue = "true";
                    options.MinimumSameSitePolicy = SameSiteMode.None;
                });
    // Add framework builder.Services.
    // The following are done in builder.Services.AddInfrastructure()
    // Register the ConfigurationBuilder instance of AuthSettings
    // JWT signing key: configured value (env var AuthSettings__SecretKey / user secrets / secret store) or, in Development only,
    // a per-machine generated key stored outside the repository. Startup fails elsewhere if it is missing or shorter than 64 bytes.
    string jwtSigningKey = JwtSigningKey.GetOrCreate(builder.Configuration, env);
    /* 
     * Highest-priority configuration source, so IOptions<AuthSettings>.SecretKey (AuthController, AuthService) sees the same key.
        How it works

        AddInMemoryCollection adds a new configuration source holding one entry: AuthSettings:SecretKey = the resolved key.
        In ASP.NET Core, a configuration source added later wins over earlier ones for the same key. This one is added after appsettings*.json, environment variables and user secrets, so it has the highest priority.
        IOptions<AuthSettings> is bound when it's first used, after the app starts, so it sees the value from this source.

        When it matters

        Key configured (environment variable, user secrets, appsettings.IntegrationTests.json): it writes back the same value that was already there, so it changes nothing.
        Development with no key configured: the generated key would otherwise exist only in the local variable. This makes it visible to the AuthSettings options as well.     
    */
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { [JwtSigningKey.ConfigurationKey] = jwtSigningKey });
    IConfigurationSection authSettings = builder.Configuration.GetSection(nameof(AuthSettings));
    builder.Services.Configure<AuthSettings>(authSettings); // binds the AuthSettings section of configuration. The ExchangeRefreshTokenCommandHandler (and the gRPC AuthService) read _authSettings.SecretKey from it and pass it to JwtTokenValidator, which checks the old access token's signature during refresh.
    SymmetricSecurityKey signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)); // Build the key that JwtBearerHandler validates tokens with and that JwtFactory signs them with.
    // jwt wire up
    // Get options from app settings
    IConfigurationSection jwtAppSettingOptions = builder.Configuration.GetSection(nameof(JwtIssuerOptions));
    builder.Services.Configure<JwtIssuerOptions>(jwtAppSettingOptions);
    // Configure JwtIssuerOptions
    builder.Services.Configure<JwtIssuerOptions>(options =>
    {
        options.SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha512);
    });
    var tokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtAppSettingOptions[nameof(JwtIssuerOptions.Issuer)],

        ValidateAudience = true,
        ValidAudience = jwtAppSettingOptions[nameof(JwtIssuerOptions.Audience)],

        ValidateIssuerSigningKey = true,
        IssuerSigningKey = signingKey,

        RequireExpirationTime = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        // Claims keep their JWT names (MapInboundClaims = false below): User.Identity.Name = "sub", roles = "rol".
        NameClaimType = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub,
        RoleClaimType = Constants.Strings.JwtClaimIdentifiers.Rol
    };
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    }).AddJwtBearer(configureOptions =>
    {
        configureOptions.Audience = jwtAppSettingOptions[nameof(JwtIssuerOptions.Audience)];
        configureOptions.ClaimsIssuer = jwtAppSettingOptions[nameof(JwtIssuerOptions.Issuer)];
        configureOptions.TokenValidationParameters = tokenValidationParameters;
        configureOptions.SaveToken = true;
        // Do not rename JWT claims to legacy WS-Federation URIs (e.g. sub -> ClaimTypes.NameIdentifier).
        configureOptions.MapInboundClaims = false;
        configureOptions.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
                    context.Response.Headers.Append("Token-Expired", "true");
                return Task.CompletedTask;
            },
            // Browsers cannot set the Authorization header on WebSocket / Server-Sent Events requests, so the SignalR
            // JavaScript client sends the token as ?access_token=. Accept it only for the hub and only when no
            // Authorization header is present; negotiate and /chatHub/refresh are plain HTTP and use the header.
            OnMessageReceived = context =>
            {
                string? accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    string.IsNullOrEmpty(context.Request.Headers.Authorization) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/chatHub"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });
    // api user claim policy
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy(AuthorizationPolicies.ApiUser, policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireClaim(Constants.Strings.JwtClaimIdentifiers.Rol, Constants.Strings.JwtClaims.ApiAccess);
        });
        // ApiUser in the Identity role "Admin" (checked against the role store on every request).
        options.AddPolicy(AuthorizationPolicies.Admin, policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireClaim(Constants.Strings.JwtClaimIdentifiers.Rol, Constants.Strings.JwtClaims.ApiAccess);
            policy.AddRequirements(new AdminRequirement());
        });
    });
    // Owner-or-admin checks for account endpoints, shared by the MVC controllers and the gRPC services.
    builder.Services.AddScoped<AccountAccess>();
    builder.Services.AddScoped<IAuthorizationHandler, AdminRequirementHandler>();
    IConfigurationSection rateLimitsConfig = builder.Configuration.GetSection(nameof(SlidingWindowRateLimit));
    Log.Debug($"SlidingWindowRateLimiterOptions configuration: {rateLimitsConfig.Value}", rateLimitsConfig.Value);
    builder.Services.Configure<SlidingWindowRateLimit>(rateLimitsConfig); // binds the SlidingWindowRateLimiterOptions section of configuration.
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(RateLimitPolicies.IPAddress, context => RateLimitPartition.GetSlidingWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.IPAddressLimit)),
                Window = TimeSpan.FromSeconds(rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.Window))),
                SegmentsPerWindow = rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.SegmentsPerWindow)),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.QueueLimit)),
            }));
        // Signed-in callers are limited per user; anonymous callers per IP address (one shared "anonymous" bucket
        // would let a few clients exhaust the limit for everyone).
        options.AddPolicy(RateLimitPolicies.UserIdentity, context => RateLimitPartition.GetSlidingWindowLimiter(
            context.User.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(context.User.Identity.Name)
                ? $"user:{context.User.Identity.Name}"
                : $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.UserIdentityLimit)),
                Window = TimeSpan.FromSeconds(rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.Window))),
                SegmentsPerWindow = rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.SegmentsPerWindow)),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = rateLimitsConfig.GetValue<int>(nameof(SlidingWindowRateLimit.QueueLimit)),
            }));
    });
    // The automatic CSRF protection is the recommended defense, and most apps no longer need the token-based antiforgery system.
    // add identity
    var identityBuilder = builder.Services.AddIdentityCore<AppUser>(o =>
    {
        o.Stores.MaxLengthForKeys = 128;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredLength = 6;
        o.Tokens.ProviderMap.Add("IAMEmailConfirmation", new TokenProviderDescriptor(typeof(CustomEmailConfirmationTokenProvider<AppUser>)));
        o.Tokens.EmailConfirmationTokenProvider = "IAMEmailConfirmation";
    });
    builder.Services.AddHybridCache(options =>
    {
        /*
        https://github.com/dotnet/AspNetCore.Docs/issues/36758
        https://github.com/dotnet/AspNetCore.Docs/issues/36757
        */
        options.MaximumPayloadBytes = 100 * 1024 * 1024;
        options.MaximumKeyLength = 1024;
        options.DefaultEntryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromMinutes(5)
        };
    });
    IConfigurationSection emailSettings = builder.Configuration.GetSection(nameof(EmailSettings));
    builder.Services.Configure<EmailSettings>(emailSettings);
    builder.Services.AddTransient<IEmailSender, EmailSender>();
    IConfigurationSection redisCacheConfig = builder.Configuration.GetSection(nameof(RedisCache));
    Log.Debug($"RedisCacheConfigSection: {redisCacheConfig.Value}", redisCacheConfig.Value);
    builder.Services.Configure<RedisCache>(redisCacheConfig);
    identityBuilder = new IdentityBuilder(identityBuilder.UserType, typeof(IdentityRole), identityBuilder.Services);
    identityBuilder.AddEntityFrameworkStores<AppIdentityDbContext>().AddDefaultTokenProviders();//.AddDefaultUI();
    if (!string.IsNullOrEmpty(builder.Configuration["Cors:Domains"]))
        builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
                              {
                                  policy.WithOrigins(builder.Configuration["Cors:Domains"]!.Split(','))
                                      .AllowAnyHeader()
                                      .AllowAnyMethod()
                                      .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
                              }));
    builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
    {
        // https://learn.microsoft.com/en-us/aspnet/core/web-api/?view=aspnetcore-10.0
        // To preserve the default behavior, capture the original delegate to call later.
        var builtInFactory = options.InvalidModelStateResponseFactory;
        options.InvalidModelStateResponseFactory = context =>
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
            // Perform logging here.
            logger.LogError($"ModelState: {context.ModelState}");

            // Invoke the default behavior, which produces a ValidationProblemDetails
            // response.
            // To produce a custom response, return a different implementation of 
            // IActionResult instead.
            return builtInFactory(context);
        };
    });
    builder.Services.AddOpenApi("AspNetCoreWebApi"); // https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi
    builder.Services.AddFluentValidationAutoValidation().AddFluentValidationClientsideAdapters();
    builder.Services.AddAutoMapper(cfg =>
    {
        cfg.AddMaps(typeof(IdentityProfile).Assembly);
        cfg.AddMaps(typeof(GrpcProfile).Assembly);
        cfg.AddMaps(typeof(ResponseProfile).Assembly);
    });
    builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(Assembly.GetExecutingAssembly()));
    builder.Services.AddScoped<IPipelineBehavior<ConfirmEmailCommand, ResponseBase>, LoggingBehavior<ConfirmEmailCommand, ResponseBase>>();
    builder.Services.AddScoped<IPipelineBehavior<ConfirmEmailChangeCommand, ResponseBase>, LoggingBehavior<ConfirmEmailChangeCommand, ResponseBase>>();
    builder.Services.AddScoped<IPipelineBehavior<GenerateChangeEmailTokenCommand, CodeResponse>, LoggingBehavior<GenerateChangeEmailTokenCommand, CodeResponse>>();
    builder.Services.AddScoped<IPipelineBehavior<RegisterUserCommand, RegisterUserResponse>, LoggingBehavior<RegisterUserCommand, RegisterUserResponse>>();
    builder.Services.AddScoped<IPipelineBehavior<LogInCommand, LogInResponse>, LoggingBehavior<LogInCommand, LogInResponse>>();
    builder.Services.AddScoped<IPipelineBehavior<ExchangeRefreshTokenCommand, ExchangeRefreshTokenResponse>, LoggingBehavior<ExchangeRefreshTokenCommand, ExchangeRefreshTokenResponse>>();
    builder.Services.AddScoped<IPipelineBehavior<GenerateNew2FARecoveryCodesCommand, GenerateNew2FARecoveryCodesResponse>, LoggingBehavior<GenerateNew2FARecoveryCodesCommand, GenerateNew2FARecoveryCodesResponse>>();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddGrpc();
    builder.Services.AddGrpcReflection();
    builder.Services.AddSignalR();
    /* Change to use Name as the user identifier for SignalR
       WARNING: This requires that the source of your JWT token 
       ensures that the Name claim is unique!
       If the Name claim isn't unique, users could receive messages 
       intended for a different user!
    */
    builder.Services.AddSingleton<IUserIdProvider, NameUserIdProvider>();
    builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
    // Change to use email as the user identifier for SignalR
    // builder.Services.AddSingleton<IUserIdProvider, EmailBasedUserIdProvider>();
    builder.Services.ConfigureApplicationCookie(o =>
    {
        // https://learn.microsoft.com/en-us/aspnet/core/security/authentication/accconfirm
        o.ExpireTimeSpan = TimeSpan.FromHours(1); // The default inactivity timeout is 14 days.
        o.SlidingExpiration = true;
    });
    /*
     *  https://learn.microsoft.com/en-us/aspnet/core/performance/caching/output
     *  options: https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.outputcaching.outputcacheoptions
        builder: https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.outputcaching.outputcachepolicybuilder
        
        By default, output caching follows these rules:

        Only HTTP 200 responses are cached.
        Only HTTP GET or HEAD requests are cached.
        Responses that set cookies aren't cached.
        Responses to authenticated requests aren't cached.
        The following code applies all of the default caching rules to all of an app's endpoints:    
    */
    builder.Services.AddOutputCache(option =>
    {
        //  If an expiration time isn't specified, it defaults to one minute.
        option.AddBasePolicy(builder => builder.Tag("tag-all").Cache()); // a way to evict all cache entries for all endpoints.
        option.AddBasePolicy(builder => builder.AddPolicy<OutputCachePolicy>().Cache(), false); // Enables caching for the current request if not already enabled.
        option.AddPolicy("Query", builder => builder.SetVaryByQuery("culture"));
        option.AddPolicy("NoCache", builder => builder.NoCache());
        option.AddPolicy("NoLock", builder => builder.SetLocking(false));
    });
    // WARNING: use *either* the NameUserIdProvider *or* the 
    // EmailBasedUserIdProvider, but do not use both. 
    // Register Infrastructure Services
    builder.Services.AddInfrastructure(builder.Configuration, env, _isIntegrationTests).AddCore().AddOutputPorts();
    if (env.IsProduction() || env.IsStaging())
    {
        if (string.IsNullOrEmpty(builder.Configuration["ConnectionStrings:Default"]))
            throw new ArgumentNullException($"Invalid connection string!");
        builder.Services.AddHealthChecks()
        .AddLivenessHealthCheck("Liveness", HealthStatus.Unhealthy, new List<string>() { "live" })
        .AddReadinessHealthCheck("Readiness", HealthStatus.Unhealthy, new List<string> { "ready" })
        .AddNpgSql(builder.Configuration["ConnectionStrings:Default"], "SELECT 1;", null, "PostgreSQL Health Check", HealthStatus.Unhealthy, new List<string> { "Database" })
        .AddDbContextCheck<AppDbContext>("AppDbContext", HealthStatus.Unhealthy, new List<string> { "DbContext" });
    }
    builder.Services.AddHostedService<StartupBackgroundService>()
        .AddSingleton<ReadinessHealthCheck>()
        .AddSingleton<LivenessHealthCheck>();
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.All;
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("10.0.0.0"), 16)); // Load Balancer / VPC Network
    });
    builder.Services.AddHsts(options =>
    {
        options.Preload = true;
        options.IncludeSubDomains = true;
        options.MaxAge = TimeSpan.FromDays(60);
        //options.ExcludedHosts.Add("example.com");
        //options.ExcludedHosts.Add("www.example.com");
    });
    builder.Services.AddHttpsRedirection(options =>
    {
        options.RedirectStatusCode = StatusCodes.Status307TemporaryRedirect;
    });
    builder.Services.AddHttpLogging(logging =>
    {
        logging.LoggingFields = HttpLoggingFields.All;
        logging.RequestHeaders.Add("sec-ch-ua");
        logging.ResponseHeaders.Add("MyResponseHeader");
        logging.MediaTypeOptions.AddText("application/javascript");
        logging.RequestBodyLogLimit = 4096;
        logging.ResponseBodyLogLimit = 4096;
    });
    if (env.IsProduction())
        builder.Services.AddAllElasticApm();
    builder.Services.AddMcpServer()
        .WithHttpTransport(o =>
        {
            o.Stateless = true;
            // https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/transports/transports.md
            // https://github.com/modelcontextprotocol/csharp-sdk/issues/1785
            // Set SessionMode = HttpServerSessionMode.Stateful explicitly when your server needs stateful sessions for unsolicited notifications, resource subscriptions, or per-client isolation.
            //o.SessionMode = HttpServerSessionMode.Stateless;
        }).WithToolsFromAssembly();
    var app = builder.Build();
    app.UseSerilogRequestLogging();
    app.UseSerilogMemoryUsageExact();
    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi().CacheOutput();
        app.UseDeveloperExceptionPage();
        app.MapGrpcReflectionService();
    }
    else
    {
        app.UseExceptionHandler(builder => builder.Run(async context =>
            {
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
                var error = context.Features.Get<IExceptionHandlerFeature>();
                if (error != null)
                {
                    context.Response.AddApplicationError(error.Error.Message);
                    await context.Response.WriteAsync(error.Error.Message).ConfigureAwait(false);
                }
            }));
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }
    //app.UseHttpLogging(); https://github.com/dotnet/aspnetcore/issues/39317
    app.UseForwardedHeaders();
    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseCookiePolicy(new CookiePolicyOptions() { HttpOnly = HttpOnlyPolicy.Always, Secure = CookieSecurePolicy.Always });
    app.UsePathBase(pathBase);
    app.UseRouting();
    // After UseRouting: HttpLoggingMiddleware reads [HttpLogging] endpoint metadata on entry, so before routing it is silently ignored.
    app.UseWhen(ctx => ctx.Request.ContentType != "application/grpc", builder => builder.UseHttpLogging());
    app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true }); // Must be added between UseRouting and UseEndpoints
    app.UseCors(); // UseCors must be called before UseResponseCaching, after UseRouting, but before UseAuthorization
    app.UseOutputCache(); // UseOutputCache must be called after UseCors an after UseRouting.
    app.UseResponseCaching();
    app.UseAuthentication(); // The order in which you register the SignalR and ASP.NET Core authentication middleware matters. Always call UseAuthentication before UseSignalR so that SignalR has a user on the HttpContext.
    app.UseAuthorization();
    app.UseRateLimiter(); // After UseRouting so [EnableRateLimiting] endpoint metadata is available
    app.UseWebSockets();
    app.UseSwaggerUI(c => c.SwaggerEndpoint($"{pathBase}/openapi/AspNetCoreWebApi.json", "AspNetCoreWebApi V11.0"));
    app.Use(async (context, next) =>
    {
        /* Request method, scheme, and path
         * _logger.LogInformation($"Method: {context.Request.Method}, Scheme: {context.Request.Scheme}, PathBase: {context.Request.PathBase}, Path: {context.Request.Path}, IP: {context.Connection.RemoteIpAddress}, Host: {context.Request.Host}, ContentLength: {context.Request.ContentLength}");
         * The following should have been handled by Serilog.Enrichers.HttpContext configured in appsettings.json
         * https://www.nuget.org/packages/Serilog.Enrichers.HttpContext : outputTemplate: "[{Timestamp:HH:mm:ss}] {Level:u3} ClientIP: {ClientIp} CorrelationId: {CorrelationId} header-name: {headername} {Message:lj}{NewLine}{Exception}"
         * https://github.com/elastic/ecs-dotnet
         */
        context.Request.EnableBuffering(); // Note: If controllers or model binding read the body before logging, add middleware at the start of the pipeline to enable buffering:
        RequestLog requestLog = new RequestLog(context.Request.Method,
                                            context.Request.Scheme,
                                            context.Request.Protocol,
                                            context.Request.PathBase,
                                            context.Request.Path,
                                            context.Request.Host.ToString()
                                            /*context.Request.ContentLength,
                                            context.Connection?.RemoteIpAddress?.ToString(), Use Serilog.Enrichers.HttpContext.WithClientIp
                                            context.Request.QueryString.ToString(), WithRequestQuery 
                                            context.Request.ContentType,*/
                                            );
        app.Logger.LogInformation(JsonSerializer.Serialize(requestLog)); // geoip works with JSON format
        // Headers
        //foreach (var header in context.Request.Headers)
        //    _logger.LogInformation("Header: {KEY}: {VALUE}", header.Key, header.Value);
        // Connection: RemoteIp
        context.Request.PathBase = new PathString(pathBase); // Kubernetes ingress rule.
        context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        // https://dotnetthoughts.net/implementing-content-security-policy-in-aspnetcore/
        context.Response.Headers.Append("Content-Security-Policy", "script-src 'self' 'unsafe-inline' cdn.jsdelivr.net cdnjs.cloudflare.com;");
        context.Response.GetTypedHeaders().CacheControl = new Microsoft.Net.Http.Headers.CacheControlHeaderValue()
        {
            Public = true,
            MaxAge = TimeSpan.FromSeconds(10)
        };
        context.Response.Headers[Microsoft.Net.Http.Headers.HeaderNames.Vary] = new string[] { "Accept-Encoding" };
        // The automatic CSRF protection is the recommended defense, and most apps no longer need the token-based antiforgery system.
        await next(context);
    });
    // Print registered tool count at startup
    var toolCount = typeof(Program).Assembly.GetTypes()
        .SelectMany(t => t.GetMethods())
        .Count(m => m.GetCustomAttributes(typeof(ModelContextProtocol.Server.McpServerToolAttribute), true).Any());
    app.Logger.LogInformation($"Starting MCP Server with {toolCount} registered tools.");
    app.MapMcp("/mcp"); //.RequireAuthorization(); https://github.com/modelcontextprotocol/csharp-sdk/issues/1782#issuecomment-5579131647
    app.MapRazorPages();
    app.MapControllers();
    app.MapHub<ChatHub>("/chatHub", o =>
    {
        o.Transports = HttpTransportType.WebSockets;
        // https://learn.microsoft.com/en-gb/aspnet/core/signalr/authn-and-authz?view=aspnetcore-11.0#authentication-refresh
        o.EnableAuthenticationRefresh = true;
        o.CloseOnAuthenticationExpiration = true;

        // Optional: inspect the refreshed identity and decide whether to accept it.
        o.OnAuthenticationRefresh = context =>
        {
            string? previousSubject = context.PreviousUser.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            string? newSubject = context.NewUser.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            return Task.FromResult(
                previousSubject is not null &&
                string.Equals(previousSubject, newSubject, StringComparison.Ordinal));
        };
    });
    app.MapGrpcService<AccountsService>();
    app.MapGrpcService<AuthService>();
    app.MapGrpcService<PingService>();
    if (app.Environment.IsStaging() || app.Environment.IsProduction())
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions()
        {
            AllowCachingResponses = false,
            Predicate = healthCheck => healthCheck.Tags.Contains("live") || healthCheck.Tags.Contains("Database") || healthCheck.Tags.Contains("DbContext")
        });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions()
        {
            AllowCachingResponses = false,
            Predicate = healthCheck => healthCheck.Tags.Contains("ready") || healthCheck.Tags.Contains("Database") || healthCheck.Tags.Contains("DbContext")
        });
    }
    IHostApplicationLifetime lifetime = app.Lifetime;
    if (app.Environment.IsStaging() || app.Environment.IsProduction())
        lifetime.ApplicationStarted.Register(() => AppStarted(app.Logger, app.Services.GetRequiredService<ReadinessHealthCheck>()));
    lifetime.ApplicationStopping.Register(() => app.Logger.LogInformation($"{typeof(Program).Assembly.GetName().Name} stopping..."));
    lifetime.ApplicationStopped.Register(() => app.Logger.LogInformation($"{typeof(Program).Assembly.GetName().Name} stopped!"));
    app.Run();
}
catch (Exception ex) when (ex.GetType().Name is not "HostAbortedException") // https://github.com/dotnet/runtime/issues/60600
{
    Log.Fatal($"Exception: {ex.Message}");
}
finally
{
    Log.CloseAndFlush();
}
static void AppStarted(Microsoft.Extensions.Logging.ILogger logger, ReadinessHealthCheck readinessHealthCheck)
{
    logger.LogInformation($"{typeof(Program).Assembly.GetName().Name} started!");
    readinessHealthCheck.StartupCompleted = true;
}
public partial class Program { } // so you can reference it from tests