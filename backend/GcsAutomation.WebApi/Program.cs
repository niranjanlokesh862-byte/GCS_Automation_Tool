using System.Text.Json.Serialization;
using GcsAutomation.Application;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Infrastructure;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.WebApi.Hubs;
using GcsAutomation.WebApi.Middleware;
using GcsAutomation.WebApi.Services;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GCS Automation Tool API",
        Version = "v1",
        Description = "Enterprise WERCS GCS Workflow Automation API (.NET 9). Note: .NET 9 EoS requires company approval before production deployment."
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularFrontend", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:4200", "https://localhost:4200"];
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services
    .AddAuthentication(CompanyAuthenticationHandler.SchemeName)
    .AddScheme<CompanyAuthOptions, CompanyAuthenticationHandler>(
        CompanyAuthenticationHandler.SchemeName,
        options =>
        {
            builder.Configuration.GetSection(CompanyAuthOptions.SectionName).Bind(options);
            if (builder.Environment.IsDevelopment())
            {
                options.AllowDevelopmentHeaderAuth = builder.Configuration.GetValue("Authentication:AllowDevelopmentHeaderAuth", true);
            }
        });

builder.Services.AddAuthorization();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();
builder.Services.AddScoped<IWorkflowNotificationPublisher, SignalRWorkflowNotificationPublisher>();

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "GCS Automation Tool API v1");
    });
}

app.UseHttpsRedirection();
app.UseCors("AngularFrontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<JobWorkflowHub>("/hubs/workflow");

app.Run();

public partial class Program { }
