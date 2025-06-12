using Common.Core.Extensions;
using Common.Core.Log;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using Microsoft.Extensions.FileProviders;
using System.IO;
using System.Text.Json.Serialization;
using TrueOrigin.Core;
using TrueOrigin.Core.Configuration;
using TrueOrigin.MetricsCollector;

namespace TrueOrigin.Service
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var dashboardOrigin = "dashboard";
            var builder = WebApplication.CreateBuilder(args);

            //foreach (var kvp in builder.Configuration.AsEnumerable())
            //{
            //    Console.WriteLine($"{kvp.Key} = {kvp.Value}");
            //}

            // Add services to the container.
            RegisterServices(builder.Services, builder.Configuration);
            // Add services to the container.
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.WithOrigins("http://localhost:5173", "http://localhost:7177", "http://192.168.0.199:7177")
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            builder.Services.AddControllers()
                .AddJsonOptions(opts =>
                {
                    var enumConverter = new JsonStringEnumConverter();
                    opts.JsonSerializerOptions.Converters.Add(enumConverter);
                });

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            var logger = app.Services.GetRequiredService<ILogger>();
            logger.LogInfo("Starting the application");

            using (var cts = new CancellationTokenSource(TimeSpan.FromMinutes(1)))
            {
                await ValidateInitializables(app.Services.GetRequiredService<IEnumerable<IInitializable>>(), logger, cts.Token);
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // NOTE!!!! This has to come before SPA stuff to "take" the /api/... routes
            app.MapControllers();

            var fileProvider = new PhysicalFileProvider(Path.GetFullPath(
                            PathExtensions.ResolveRelativePathToAssemblyLocation(app.Configuration.GetValue<string>("WebHostingConfiguration:FileRootRelative")!)));
            app.UseSpaStaticFiles(new StaticFileOptions
            {
                RedirectToAppendTrailingSlash = true,
                FileProvider = fileProvider,
            });
            app.UseSpa(config =>
            {
                config.Options.DefaultPage = "/index.html";
                config.Options.DefaultPageStaticFileOptions = new StaticFileOptions
                {
                    FileProvider = fileProvider,
                };
            });

            app.UseCors();

            app.Run();
            logger.LogInfo("Stopping the application");
        }

        static async Task ValidateInitializables(IEnumerable<IInitializable> initializables, ILogger logger, CancellationToken token)
        {
            await logger.LogInfoAsync("Initializing objects", token);
            var count = 0;
            foreach (var initializable in initializables)
            {
                await initializable.InitAsync(token);
                count++;
            }
            await logger.LogInfoAsync($"Successfully initialized {count} initializables", token);
        }

        private static void RegisterServices(IServiceCollection services, IConfigurationRoot configuration)
        {
            services.RegisterConfig<ServerConfig>(configuration.GetSection("MetricsConfig"));
            services.RegisterMetricCollectors(configuration.GetSection("MetricCollectorConfiguration"));
            services.RegisterLogger(configuration);
            services.RegisterMetricsServices(configuration.GetSection("MetricsConfig"));

            services.RegisterMetricsProcessingServices();
        }
    }
}