using System.Reflection;
using ChatBotApi.API.Middleware;
using ChatBotApi.Application.Common.Behaviours;
using ChatBotApi.Application.Common.Interfaces;
using ChatBotApi.Application.Features.Chat.Services;
using ChatBotApi.Infrastructure.AI;
using ChatBotApi.Infrastructure.Persistence;
using ChatBotApi.Infrastructure.Persistence.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add Database Context
builder.Services.AddDbContext<ChatDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Add HTTP Client Factory
builder.Services.AddHttpClient();

// Add Scoped Services
builder.Services.AddScoped<IChatRepository, ChatRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAIProvider, GroqProvider>();

// Add RAG Services
builder.Services.AddSingleton<SmartComponents.LocalEmbeddings.LocalEmbedder>();
builder.Services.AddScoped<IEmbeddingService, EmbeddingService>();
builder.Services.AddHttpClient<IQdrantService, QdrantService>();
builder.Services.AddScoped<IIndexingService, IndexingService>();
builder.Services.AddScoped<IPromptBuilder, PromptBuilder>();
builder.Services.AddScoped<ChatDbSeeder>();

// Add MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

// Add FluentValidation
builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

// Configure JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = false,
        ValidateIssuerSigningKey = false
    };
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Ensure the database is created and seeded
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
    context.Database.Migrate();

    var seeder = scope.ServiceProvider.GetRequiredService<ChatDbSeeder>();
    await seeder.SeedAsync();
    
    // Attempt auto-indexing on startup if Qdrant is available
    var qdrantService = scope.ServiceProvider.GetRequiredService<IQdrantService>();
    var indexingService = scope.ServiceProvider.GetRequiredService<IIndexingService>();
    try
    {
        if (await qdrantService.IsHealthyAsync())
        {
            await qdrantService.CreateCollectionAsync();
            await indexingService.ReindexAllAsync();
        }
        else
        {
            Console.WriteLine("Warning: Qdrant service is not running or unreachable at startup.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Warning: Failed to auto-initialize Qdrant indexing: {ex.Message}");
    }
}

// Use Custom Exception Handler Middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowAngular");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
