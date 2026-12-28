using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Mime;
using System.Text.Json;

using FluentValidation;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.IdentityModel.Tokens;

using Sendify.Api.Endpoints;
using Sendify.Api.Http;
using Sendify.Api.Otp;
using Sendify.Api.Validation;
using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Contact;
using Sendify.Application.Localization;
using Sendify.Application.Matching;
using Sendify.Application.Registration;
using Sendify.Application.SendRequests;
using Sendify.Application.Telegram;
using Sendify.Application.Trips;
using Sendify.Domain.Common;
using Sendify.Domain.Services;
using Sendify.Infrastructure;
using Sendify.Infrastructure.Persistence;
using Sendify.Infrastructure.Security;
using Sendify.Shared;

using Swashbuckle.AspNetCore;

namespace Sendify.Api.Hosting;

internal sealed record SendifyRuntime(bool IsConfigured);

internal static class SendifyCors
{
    public const string Policy = "sendify-web";
}

internal static class SendifyApiBuilder
{
    private static readonly string[] SupportedCultures = ["en", "en-US", "az", "az-AZ", "ru", "ru-RU"];

    public static void AddSendifyApi(this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        var connectionString = configuration.GetConnectionString("Default");
        var phoneKey = configuration["SENDIFY_PHONE_ENCRYPTION_KEY"];
        var lookupKey = configuration["SENDIFY_PHONE_LOOKUP_KEY"];
        var jwtKey = configuration["SENDIFY_JWT_SIGNING_KEY"];
        var configured = !string.IsNullOrWhiteSpace(connectionString)
            && !string.IsNullOrWhiteSpace(phoneKey)
            && !string.IsNullOrWhiteSpace(lookupKey)
            && !string.IsNullOrWhiteSpace(jwtKey);

        builder.Services.AddSingleton(new SendifyRuntime(configured));
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        });
        builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
        builder.Services.AddScoped<IErrorText, ErrorText>();
        builder.Services.Configure<RequestLocalizationOptions>(options =>
        {
            var cultures = SupportedCultures.Select(code => new CultureInfo(code)).ToList();
            options.SetDefaultCulture("en");
            options.SupportedCultures = cultures;
            options.SupportedUICultures = cultures;
            options.ApplyCurrentCultureToResponseHeaders = true;
        });

        var origins = configuration.GetSection("Cors:Origins").Get<string[]>();
        if (origins is null || origins.Length == 0)
        {
            origins = ["http://localhost:5173"];
        }

        if (origins.Any(static origin => string.Equals(origin, "*", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Cors:Origins cannot include '*' when credentialed cookies are allowed.");
        }

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(SendifyCors.Policy, policy =>
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
        });
        builder.Services.AddOpenApi();
        builder.Services.AddValidators();

        if (!configured)
        {
            builder.Services.AddAuthorization();
            return;
        }

        builder.Services.AddSendifyInfrastructure(
            connectionString!,
            SendifyCryptoKeys.FromBase64(phoneKey!, lookupKey!, jwtKey!));
        builder.Services.AddSendifyUseCases(builder.Environment, configuration);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<SendifyCryptoKeys>((options, keys) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = JwtAccessTokenIssuer.TokenIssuer,
                    ValidateAudience = true,
                    ValidAudience = JwtAccessTokenIssuer.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keys.JwtSigningKey),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                };
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        if (context.Response.HasStarted)
                        {
                            return;
                        }

                        var text = context.HttpContext.RequestServices.GetRequiredService<IErrorText>();
                        var error = ApplicationErrors.From(ErrorCodes.AuthRequired, text);
                        context.Response.StatusCode = error.StatusCode;
                        await context.Response.WriteAsJsonAsync(
                            new ApiProblem(error.Code, error.Message, error.StatusCode, [new ApiError(error.Code, error.Message)]),
                            JsonSerializerOptions.Web,
                            MediaTypeNames.Application.ProblemJson,
                            context.HttpContext.RequestAborted);
                    },
                };
            });
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }

    public static async Task UseSendifyApiAsync(this WebApplication app)
    {
        var runtime = app.Services.GetRequiredService<SendifyRuntime>();
        if (runtime.IsConfigured && app.Environment.IsDevelopment())
        {
            await SendifyDatabaseMigrator.ApplyAsync(app.Services);
        }

        app.UseExceptionHandler();
        app.UseRequestLocalization();
        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        app.UseCors(SendifyCors.Policy);
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Sendify API v1");
            options.RoutePrefix = "swagger";
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.Use(async (context, next) =>
        {
            if (!runtime.IsConfigured && context.Request.Path.StartsWithSegments("/api"))
            {
                var text = context.RequestServices.GetRequiredService<IErrorText>();
                var error = ApplicationErrors.From(ErrorCodes.ApiNotConfigured, text);
                context.Response.StatusCode = error.StatusCode;
                await context.Response.WriteAsJsonAsync(
                    new ApiProblem(error.Code, error.Message, error.StatusCode, [new ApiError(error.Code, error.Message)]),
                    JsonSerializerOptions.Web,
                    MediaTypeNames.Application.ProblemJson,
                    context.RequestAborted);
                return;
            }

            await next(context);
        });
        app.MapOpenApi().AllowAnonymous();
        app.MapSendifyEndpoints();
    }

    private static WebApplication MapSendifyEndpoints(this WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1");
        AuthEndpoints.Map(v1);
        TripEndpoints.Map(v1);
        SendRequestEndpoints.Map(v1);
        ContactEndpoints.Map(v1);
        return app;
    }

    private static void AddValidators(this IServiceCollection services)
    {
        services.AddScoped<IValidator<SendOtpRequest>, SendOtpRequestValidator>();
        services.AddScoped<IValidator<VerifyOtpRequest>, VerifyOtpRequestValidator>();
        services.AddScoped<IValidator<RefreshSessionRequest>, RefreshSessionRequestValidator>();
        services.AddScoped<IValidator<TelegramAuthRequest>, TelegramAuthRequestValidator>();
        services.AddScoped<IValidator<PostTripBody>, PostTripBodyValidator>();
        services.AddScoped<IValidator<ChangeTripStatusRequest>, ChangeTripStatusRequestValidator>();
        services.AddScoped<IValidator<PostSendRequestBody>, PostSendRequestBodyValidator>();
        services.AddScoped<IValidator<ChangeSendRequestStatusRequest>, ChangeSendRequestStatusRequestValidator>();
        services.AddScoped<IValidator<CreateContactEventRequest>, CreateContactEventRequestValidator>();
    }

    private static void AddSendifyUseCases(this IServiceCollection services, IHostEnvironment environment, IConfiguration configuration)
    {
        services.AddSingleton(ReadTelegramSettings(configuration));
        services.AddScoped<ITelegramInitDataVerifier, TelegramInitDataVerifier>();
        services.AddSingleton<OtpIssuer>();
        services.AddSingleton<MatchingService>();
        if (environment.IsDevelopment())
        {
            services.AddSingleton<IOtpSender, DevelopmentOtpSender>();
        }
        else
        {
            services.AddSingleton<IOtpSender, UnconfiguredOtpSender>();
        }

        services.AddScoped<RequestRegistrationOtpHandler>();
        services.AddScoped<VerifyRegistrationOtpHandler>();
        services.AddScoped<SessionIssuer>();
        services.AddScoped<TelegramSessionHandler>();
        services.AddScoped<RotateRefreshTokenHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<PostTripHandler>();
        services.AddScoped<ChangeTripStatusHandler>();
        services.AddScoped<GetTripHandler>();
        services.AddScoped<ListMyTripsHandler>();
        services.AddScoped<PostSendRequestHandler>();
        services.AddScoped<CloseSendRequestHandler>();
        services.AddScoped<GetSendRequestHandler>();
        services.AddScoped<ListMySendRequestsHandler>();
        services.AddScoped<ListSendRequestMatchesHandler>();
        services.AddScoped<ListTripMatchesHandler>();
        services.AddScoped<InitiateContactHandler>();
    }

    private static TelegramAuthSettings ReadTelegramSettings(IConfiguration configuration)
    {
        var botToken = configuration["SENDIFY_TELEGRAM_BOT_TOKEN"];
        var maxAge = TelegramAuthSettings.DefaultInitDataMaxAge;
        var raw = configuration["SENDIFY_TELEGRAM_INITDATA_MAX_AGE_SECONDS"];
        if (int.TryParse(raw, out var seconds) && seconds > 0)
        {
            maxAge = TimeSpan.FromSeconds(seconds);
        }

        return new TelegramAuthSettings(botToken, maxAge);
    }
}
