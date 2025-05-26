using Common.Core.Log;
using Common.DependencyInjection;
using Common.Primitives.Initializable;
using Common.Primitives.Log;
using System.Text.Json.Serialization;
using TrueOrigin.Core;
using TrueOrigin.Server.Configuration;
using TrueOrigin.Server.Processing;

namespace TrueOrigin.Server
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
                options.AddPolicy(name: dashboardOrigin, policy =>
                {
                    policy.WithOrigins("http://localhost:5173", "http://localhost:3000", "http://192.168.0.199:30019")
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

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseCors(dashboardOrigin);

            app.UseAuthorization();


            app.MapControllers();

            var logger = app.Services.GetRequiredService<ILogger>();
            logger.LogInfo("Starting the application");
            var initializables = app.Services.GetRequiredService<IEnumerable<IInitializable>>();
            await ValidateInitializables(initializables, logger, CancellationToken.None);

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
            services.RegisterConfig<MetricsConfig>(configuration.GetSection("MetricsConfig"));
            services.RegisterLogger(configuration);
            services.RegisterMetricsServices(configuration.GetSection("MetricsConfig"));

            services.AddSingleton<FileProcessor>();
            services.AddHostedService<IngestionMetricsProcessingService>();
            services.AddHostedService<InternalMetricsProcessingService>();
        }
    }
}