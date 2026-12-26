using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Salto.Api.Api.Hubs;
using Salto.Api.Application.Abstractions.Auth;
using Salto.Api.Application.Abstractions.Cache;
using Salto.Api.Application.Abstractions.Messaging;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Auth.Commands.Login;
using Salto.Api.Application.Auth.Commands.Register;
using Salto.Api.Application.Auth.Queries.Me;
using Salto.Api.Application.Links.Commands.DeleteLink;
using Salto.Api.Application.Links.Commands.RequestLink;
using Salto.Api.Application.Links.Commands.UpdateLink;
using Salto.Api.Application.Links.Queries.GetLink;
using Salto.Api.Application.Links.Queries.ListClicks;
using Salto.Api.Application.Links.Queries.ListLinks;
using Salto.Api.Application.Links.Queries.Redirect;
using Salto.Api.Application.Options;
using Salto.Api.Infrastructure.Messaging;
using Salto.Api.Infrastructure.Postgres;
using Salto.Api.Infrastructure.Redis;
using Salto.Api.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

var postgresConnectionString = builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(postgresConnectionString))
{
    throw new InvalidOperationException("ConnectionStrings__Postgres não configurada. Defina a variável de ambiente antes de subir a API.");
}

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();

builder.Services.Configure<SaltoOptions>(builder.Configuration.GetSection(SaltoOptions.SectionName));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection(RedisOptions.SectionName));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = key,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// Application
builder.Services.AddScoped<RegisterHandler>();
builder.Services.AddScoped<LoginHandler>();
builder.Services.AddScoped<MeHandler>();
builder.Services.AddScoped<RequestLinkCreationHandler>();
builder.Services.AddScoped<UpdateLinkHandler>();
builder.Services.AddScoped<DeleteLinkHandler>();
builder.Services.AddScoped<ListLinksHandler>();
builder.Services.AddScoped<GetLinkHandler>();
builder.Services.AddScoped<ListClicksHandler>();
builder.Services.AddScoped<RedirectHandler>();

// Infrastructure
builder.Services.AddDbContext<SaltoDbContext>(options => options.UseNpgsql(postgresConnectionString));
builder.Services.AddScoped<ILinkRepository, LinkRepository>();
builder.Services.AddScoped<ILinkRequestRepository, LinkRequestRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IPasswordHasherPort, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddHostedService<DatabaseMigrator>();

builder.Services.AddSingleton<PostgresProbe>();
builder.Services.AddSingleton<IRedisConnectionFactory, RedisConnectionFactory>();
builder.Services.AddSingleton<ILinkCache, LinkCache>();
builder.Services.AddSingleton<IRabbitMqTopology, RabbitMqTopology>();
builder.Services.AddSingleton<IClickEventPublisher, ClickEventPublisher>();
builder.Services.AddSingleton<ILinkCreationPublisher, LinkCreationPublisher>();
builder.Services.AddSingleton<ILinkResultPublisher, LinkResultPublisher>();
builder.Services.AddHostedService<LinkResultConsumerService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Salto API",
        Version = "v1",
        Description = "API do encurtador de links Salto: criação assíncrona via RabbitMQ, redirect com cache-aside e atualizações em tempo real por SignalR."
    });

    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe o token JWT."
    };
    options.AddSecurityDefinition("Bearer", scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { { scheme, Array.Empty<string>() } });

    var xmlFile = Path.Combine(AppContext.BaseDirectory, "Salto.Api.xml");
    if (File.Exists(xmlFile))
    {
        options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
    }
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "Salto API";
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Salto API v1");
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<LinksHub>("/hubs/links");

app.Run();
