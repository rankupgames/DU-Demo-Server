using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Project_DU_Main_Console.Database;
using Project_DU_Main_Console.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Project_DU_Main_Console
{
    // This is the Startup class. ASP.NET Core automatically calls this class at runtime to configure the app's services and pipeline.
    public class Startup
    {
        // Forwarded headers are enabled for hosted reverse-proxy deployments.
        // This method gets called by the runtime. It's used to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.All;
                // Trust reverse-proxy forwarding in hosted deployments.
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            });

            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy",
                    builder => builder
                        .WithOrigins("https://cms-demo.example.com")
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials()
                        .WithExposedHeaders("X-SignalR-User-Agent", "X-Requested-With")
                        .WithHeaders("X-SignalR-User-Agent", "X-Requested-With")
                        .SetIsOriginAllowed(_ => true));
            });

            services.AddSignalR(options =>
            {
                options.EnableDetailedErrors = true;
                options.KeepAliveInterval = TimeSpan.FromSeconds(10);
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
            });  // Adds SignalR services to the app.

            // Add health checks
            services.AddHealthChecks();
        }

        // This method gets called by the runtime. It's used to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // Handle forwarded headers from the hosting proxy.
            app.UseForwardedHeaders();

            app.UseRouting();  // Adds endpoint routing to the app.

            // Enable CORS before endpoints but after routing
            app.UseCors("CorsPolicy");

            // Enable WebSockets before SignalR
            app.UseWebSockets(new WebSocketOptions
            {
                KeepAliveInterval = TimeSpan.FromSeconds(30)
            });

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapHub<ServerHub>("/serverhub");

                endpoints.MapMethods("/.well-known/security.txt", new[] { HttpMethods.Get, HttpMethods.Head }, () =>
                    Results.Text("Contact: mailto:security@rankupgames.com\nExpires: 2027-12-01T00:00:00Z\n"));

                // JSON endpoint for API consumers
                endpoints.MapHealthChecks("/health", new HealthCheckOptions
                {
                    ResponseWriter = async (context, report) =>
                    {
                        context.Response.ContentType = "application/json";
                        var response = new
                        {
                            status = report.Status.ToString(),
                            checks = report.Entries.Select(e => new
                            {
                                name = e.Key,
                                status = e.Value.Status.ToString(),
                                description = e.Value.Description
                            })
                        };
                        await JsonSerializer.SerializeAsync(
                            context.Response.Body,
                            response,
                            new JsonSerializerOptions { WriteIndented = true }
                        );
                    }
                });

                // HTML endpoint for browser viewing
                endpoints.MapGet("/", async context =>
                {
                    var healthCheck = await context.RequestServices.GetRequiredService<HealthCheckService>().CheckHealthAsync();
                    context.Response.ContentType = "text/html";

                    var html = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <title>Server Health Status</title>
                        <style>
                            body {{
                                font-family: Arial, sans-serif;
                                margin: 0;
                                padding: 0;
                                display: flex;
                                flex-direction: column;
                                align-items: center;
                                justify-content: center;
                                min-height: 100vh;
                                line-height: 1.6;
                            }}
                            .container {{
                                width: 100%;
                                max-width: 800px;
                                padding: 20px;
                            }}
                            .status {{
                                padding: 20px;
                                border-radius: 5px;
                                margin: 20px 0;
                                text-align: center;
                            }}
                            .Healthy {{ background-color: #d4edda; color: #155724; }}
                            .Degraded {{ background-color: #fff3cd; color: #856404; }}
                            .Unhealthy {{ background-color: #f8d7da; color: #721c24; }}
                            h1 {{ text-align: center; color: #333; }}
                            .timestamp {{ text-align: center; color: #666; font-size: 0.9em; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <h1>Server Health Status</h1>
                            <div class='status {healthCheck.Status}'>
                                Status: {healthCheck.Status}
                            </div>
                            <div class='timestamp'>
                                Last checked: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
                            </div>
                        </div>
                    </body>
                    </html>";
                    await context.Response.WriteAsync(html);
                });
            });
        }
    }
}
