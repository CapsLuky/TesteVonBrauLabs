/// <summary>
/// Ponto de entrada da API de Gerenciamento de Dispositivos IoT.
/// Configura serviços, middleware, autenticação e endpoints da aplicação.
/// </summary>

using System.Text;
using Api;
using Api.Endpoints;
using Api.Services;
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
    .CreateBootstrapLogger();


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
    
    // Configurar políticas CORS para permitir requisições cross-origin
    builder.Services.AddCors(options =>
    {
        // Política permissiva para ambiente de desenvolvimento
        // Permite requisições do Angular frontend (porta 4200) com credenciais e Authorization header
        options.AddPolicy("DevelopmentCors", policy =>
        {
            policy.WithOrigins("http://localhost:4200")
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        });

        // Política restritiva para ambiente de produção com domínios específicos
        options.AddPolicy("ProductionCors", policy =>
        {
            policy.WithOrigins() //COLOCAR O DOMINIO AQUI
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        });
    });


    // Configurar documentação OpenAPI
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddOpenApi();
    
    // Registrar serviços das camadas da aplicação (API, Core, Infrastructure)
    builder.Services.AddApi(builder.Configuration);
    builder.Services.AddCore();
    builder.Services.AddInfrastructure(builder.Configuration);
    
    // Registrar AuthService como singleton
    builder.Services.AddSingleton<IAuthService, AuthService>();
    
    // Configurar autenticação JWT Bearer como esquema padrão
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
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

    // Configurar pipeline de requisições HTTP baseado no ambiente
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
        app.UseCors("DevelopmentCors");
    }
    else
    {
        app.UseCors("ProductionCors");
        app.UseHttpsRedirection();
    }

    // Habilitar middleware de autenticação e autorização
    app.UseAuthentication();
    app.UseAuthorization();

    // Expor documentação OpenAPI/Swagger apenas em desenvolvimento
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options => { options.SwaggerEndpoint("/openapi/v1.json", "My API V1"); });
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
}
finally
{
    Log.CloseAndFlush();
}