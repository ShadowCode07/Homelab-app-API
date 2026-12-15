using DotNetEnv;
using HomelabAPI.Application.Interfaces.Repository;
using HomelabAPI.Application.Interfaces.Services;
using HomelabAPI.Application.Services;
using HomelabAPI.Infrastructure.Data;
using HomelabAPI.Infrastructure.Repostitories;
using HomelabAPI.Presentation.ExceptionHandling;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using HomelabAPI.Infrastructure.Mqtt;

namespace HomelabAPI.Presentation
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Env.TraversePath().Load();

            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.Configure<MqttOptions>(builder.Configuration.GetSection("Mqtt"));
            
            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            builder.Services.AddScoped<IDeviceRepository, DeviceRepository>();
            builder.Services.AddScoped<IDeviceGroupRepository, DeviceGroupRepository>();
            builder.Services.AddScoped<ITelemetryRepository, TelemetryRepository>();

            builder.Services.AddScoped<IDeviceService, DeviceService>();
            builder.Services.AddScoped<IDeviceGroupService, DeviceGroupService>();
            builder.Services.AddScoped<IDeviceStatusService, DeviceStatusService>();
            builder.Services.AddScoped<ITelemetryService, TelemetryService>();
            
            builder.Services.AddHostedService<MqttStatusListener>();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy.WithOrigins("http://localhost:5173")
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            var app = builder.Build();

            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.ConfigObject.AdditionalItems["operationsSorter"] = "method";
                });
            }

            app.UseHttpsRedirection();

            app.UseCors("AllowFrontend");

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
