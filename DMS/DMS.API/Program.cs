using DLMS.Tenants;
using DMS.API.Helper;
using DMS.API.Services.GitRevisionService;
using DMS.API.StartupSetup;
using DMS.API.StartupSetup.Swagger;
using DMS.Library;
using DMS.Shared.Config;
using DMS.Shared.Constants;
using DMS.Shared.Helper;
using Asp.Versioning;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddTransient<IGitRevisionService, GitRevisionService>();
// AppConfig mapping
var appConfig = builder.Configuration.Get<DmsConfig>() // AppConfig mapping
    ?? throw new InvalidOperationException("Configuration could not be bound to DmsConfig.");

DmsConfigValidator.Validate(appConfig); // AppConfig validation
builder.Services.AddSingleton(appConfig);

//databases
builder.Services.AddDmsDatabase(appConfig.ConnectionStrings.DmsDb.Replace("{db_name}", "default"));
builder.Services.AddSharedDatabase(appConfig.ConnectionStrings.SharedDb.Replace("{db_name}", "shared"));

// Add services.
builder.Services.AddDmsServices(appConfig); //project services
builder.Services.AddTenantServices(); //tenant project services
builder.Services.SetAuthentication(appConfig);
builder.Services.AddHttpContextAccessor(); // services read the signed-in user for the audit log


// Add services to the container.
builder.Services.AddControllers();

// Only needed locally, where ng serve runs on another port; in production nginx serves both on one origin
builder.Services.AddCors(options => options.AddPolicy("Dms", policy => policy
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddApiVersioning(
                options =>
                {
                    options.ReportApiVersions = true;
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                })
            .AddApiExplorer(
                options =>
                {
                    options.SubstituteApiVersionInUrl = true;
                });

builder.Services.AddSwaggerGen(c =>
{
    c.NonNullableReferenceTypesAsRequired();
    c.SchemaFilter<SwaggerHiddenSchemaFilter>();
    c.OperationFilter<NullableFormFieldsOperationFilter>();
});
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerGenOptions>();

if (appConfig.LongMigration)
    builder.Services.AddHostedService<ExecuteMigrationsDms>();

var app = builder.Build();

if (!appConfig.LongMigration)
{
    using var startupScope = app.Services.CreateScope();
    startupScope.ExecutePendingTenantMigrations();
    await startupScope.ExecutePendingDmsMigrations(app.Logger, app.Environment.IsEnvironment(nameof(AppSettingsEnvironment.Test)));
}

app.UseCors("Dms");
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    await next();
});


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.AddSwaggerUiConfiguration();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
