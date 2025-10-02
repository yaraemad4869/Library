
using System.Text.Json;
using System.Text.Json.Serialization;
using Library.Data;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Events;

namespace Library
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Debug()
                .Enrich.FromLogContext()
                .WriteTo.Async(a => a.Console())
                .WriteTo.Async(a => a.File("logs/library.txt", rollingInterval: RollingInterval.Day))
                .CreateLogger();
            try
            {
                var builder = WebApplication.CreateBuilder(args);

                // Add services to the container.

                builder.Services.AddMemoryCache();
                builder.Services.AddResponseCaching();
                builder.Services.AddOutputCache(options =>
                {
                    options.AddBasePolicy(builder =>
                        builder.Expire(TimeSpan.FromMinutes(5)));
                });
                var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

                if (string.IsNullOrEmpty(connectionString))
                {
                    Log.Error("Default Connection string is null or empty");
                    throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
                }

                builder.Services.AddDbContext<AppDbContext>(options =>
                    options.UseLazyLoadingProxies()
                           .UseSqlServer(connectionString,
                               sqlOptions => sqlOptions.EnableRetryOnFailure(
                                   maxRetryCount: 5,
                                   maxRetryDelay: TimeSpan.FromSeconds(30),
                                   errorNumbersToAdd: null)));
                builder.Services.AddControllers().AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                });

                // Health checks
                builder.Services.AddHealthChecks()
                    .AddCheck("self", () => HealthCheckResult.Healthy("Website is healthy"))
                    .AddDiskStorageHealthCheck(
                        setup: options => options.AddDrive("C:\\", 1024),
                        name: "disk_storage",
                        failureStatus: HealthStatus.Degraded);
                // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
                builder.Services.AddOpenApi();
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen();

                builder.Services.AddHealthChecksUI(setup =>
                {
                    setup.AddHealthCheckEndpoint("API", "/health");
                    setup.SetEvaluationTimeInSeconds(30); // Check every 30 seconds
                    setup.SetMinimumSecondsBetweenFailureNotifications(60); // Notify every 60 seconds if unhealthy
                }).AddInMemoryStorage();
                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("AllowAllOrigin",
                        policy => policy.AllowAnyOrigin()
                        .AllowAnyHeader().AllowAnyMethod());
                });
                var app = builder.Build();
                using (var scope = app.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    try
                    {
                        var context = services.GetRequiredService<AppDbContext>();
                        // Apply pending migrations for AppDbContext specifically
                        context.Database.Migrate();
                        Log.Information("Database migrations applied successfully");
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "An error occurred while applying database migrations");
                    }
                }
                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    app.MapOpenApi();
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }

                app.UseHttpsRedirection();

                app.UseAuthorization();


                app.MapControllers();
                app.MapHealthChecks("/health", new HealthCheckOptions
                {
                    ResponseWriter = async (context, report) =>
                    {
                        var result = JsonSerializer.Serialize(new
                        {
                            status = report.Status.ToString(),
                            checks = report.Entries.Select(e => new
                            {
                                name = e.Key,
                                status = e.Value.Status.ToString(),
                                description = e.Value.Description,
                                exception = e.Value.Exception?.Message
                            })
                        });

                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsync(result);
                    }
                });
                app.MapHealthChecks("/health/ready", new HealthCheckOptions
                {
                    Predicate = check => check.Tags.Contains("ready")
                });

                // Liveness endpoint (minimal checks)
                app.MapHealthChecks("/health/live", new HealthCheckOptions
                {
                    Predicate = _ => false // No checks for basic liveness
                });
                app.UseResponseCaching();
                app.UseOutputCache();
                app.UseCors("AllowAllOrigin");
                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application start-up failed");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
