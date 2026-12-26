/// <summary>
/// Ponto de entrada da API de Gerenciamento de Dispositivos IoT.
/// Configura serviços, middleware, autenticação e endpoints da aplicação.
/// </summary>

using System.Text;
using Api;
using Api.Endpoints;
using Microsoft.OpenApi;
//using Api.Middleware;
using Core;
using Infrastruture;
//using Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Templates;
using Serilog.Templates.Themes;

// Configurar o Serilog para logging estruturado
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();


try
{
    Log.Information("Iniciando aplicação");
    
    var builder = WebApplication.CreateBuilder(args);
    
    // Configurar Serilog como provedor de logging principal
    builder.Services.AddSerilog((services, lc) => lc
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(new ExpressionTemplate(
            // Incluir trace e span IDs quando presentes para rastreamento distribuído
            "[{@t:HH:mm:ss} {@l:u3}{#if @tr is not null} ({substring(@tr,0,4)}:{substring(@sp,0,4)}){#end}] {@m}\n{@x}",
            theme: TemplateTheme.Code)));
    
    builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "TerraScope IoT";
        document.Components ??= new();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
        };
        foreach (var (path, item) in document.Paths)
        {
            if (!path.StartsWith("/api/device") || item.Operations == null) continue;
            foreach (var operation in item.Operations.Values)
                operation.Security = [new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                }];
        }
        return Task.CompletedTask;
    }));

    // Registrar serviços das camadas da aplicação (API, Core, Infrastructure)
    builder.Services.AddApi(builder.Configuration);
    builder.Services.AddCore();
    builder.Services.AddInfrastructure(builder.Configuration);
    
    // Configurar autenticação JWT Bearer como esquema padrão
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"] ?? 
                        throw new InvalidOperationException("JWT SecretKey is not configured")))
            };
        });
    
    builder.Services.AddAuthorization();

    var app = builder.Build();
    
    // Habilitar logging estruturado de requisições HTTP via Serilog
    app.UseSerilogRequestLogging();

    // Habilitar middleware de autenticação e autorização
    app.UseAuthentication();
    app.UseAuthorization();

    // Expor documentação OpenAPI/Swagger apenas em desenvolvimento
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options => { options.SwaggerEndpoint("/openapi/v1.json", "TerraScope IoT"); });
        app.MapScalarApiReference();
    }
    
    // Adicionar middleware de logging para webhooks
    //app.UseMiddleware<WebhookLoggingMiddleware>();
    
    // Mapear endpoint de health check
    app.MapHealthEndpoints();
    
    // Mapear endpoints de autenticação
    app.MapAuthEndpoints();
    
    // Mapear endpoints de dispositivos IoT
    DeviceIotEndpoints.Map(app);

    Log.Information("Aplicação configurada com sucesso, iniciando servidor");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Erro fatal ao iniciar a aplicação");
    throw;
}
finally
{
    Log.CloseAndFlush();
}