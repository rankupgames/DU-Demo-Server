// See https://aka.ms/new-console-template for more information

using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Project_DU_Main_Console.Core;
using Project_DU_Main_Console.Features;

namespace Project_DU_Main_Console
{
	public class Program
	{
		/// <summary>
		/// 
		/// </summary>
		private const string configPathFile = "config";
		
		/// <summary>
		/// 
		/// </summary>
		public static Config config;

		/// <summary>
		/// 
		/// </summary>
		private static IHost serverHost;

		/// <summary>
		/// used for logging
		/// </summary>
		private static ILogger<Program> _logger;
		private static ILoggerFactory _loggerFactory;

		/// <summary>
		/// 
		/// </summary>
		/// <param name="args"></param>
		public static async Task Main(string[] args)
		{
			// we want to clear the config
			config = new Config();
			
			// Create the log thread
			_loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddFilter("Microsoft", LogLevel.Trace)
                       .AddFilter("System", LogLevel.Trace)
                       .AddFilter("Program", LogLevel.Warning)
                       .AddConsole();
            });
			_logger = _loggerFactory.CreateLogger<Program>();
			
			// Ensure storage directories exist
			StorageConfig.EnsureDirectoriesExist(_logger);
			
			// set the config file
			var _configPath = Path.Combine(StorageConfig.ConfigPath, $"{configPathFile}.json");
			if (File.Exists(_configPath) == false)
			{
				TriggerLog("Config file not found, creating new one", LogLevel.Error);

				// apply the default config
				config = new Config() {
					serverDisplayName = "Sevalla Web Server",
				};

				// create the file
				await File.Create(_configPath).DisposeAsync();

				// write the config to the file
				await File.WriteAllTextAsync(_configPath, JsonConvert.SerializeObject(config, Formatting.Indented));
			}
			
			try
			{
				using var _reader = new StreamReader(File.OpenRead(_configPath));
				var _jsonData = await _reader.ReadToEndAsync();
				config = JsonConvert.DeserializeObject<Config>(_jsonData) ?? new Config();
			}
			catch (Exception e)
			{
				TriggerLog($"Error loading config: {e.Message}", LogLevel.Error);
				throw;
			}
			
			// set the server name
			TriggerLog("Starting application");
			TriggerLog($"Server Name: {config.GetServerDisplayName()}");

			// Start server with proper IP
			serverHost = CreateHostBuilder(args).Build();
			serverHost.Services.GetRequiredService<IHubContext<ServerHub>>();
			await serverHost.StartAsync();

			TriggerLog("Connection completed");
            
			// Start up extra services that have local caches
			try
			{
                // Initialize the additional services
				MediaHandler.Initialize();
				MediaCompressor.Initialize();
                
                // Start the backup task
                TriggerLog("Additional services started");
            }
			catch (Exception e)
			{
				TriggerLog($"Error starting services: {e.Message}", LogLevel.Error);
				throw;
			}

			// To keep the app running.
            TriggerLog("Server is now Running");
			await Task.Delay(Timeout.Infinite);
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="_args"></param>
		/// <returns></returns>
		private static IHostBuilder CreateHostBuilder(string[] _args)
		{
			return Host.CreateDefaultBuilder(_args).ConfigureWebHostDefaults(WebHostBuilderOptions);
		}
		
		/// <summary>
		/// 
		/// </summary>
		/// <param name="_webBuilder"></param>
		private static void WebHostBuilderOptions(IWebHostBuilder _webBuilder)
		{
			_webBuilder.ConfigureKestrel(KestrelServerOptions).UseStartup<Startup>();
		}
		
		/// <summary>
		/// 
		/// </summary>
		/// <param name="_options"></param>
		private static void KestrelServerOptions(KestrelServerOptions _options)
		{
			_options.Listen(IPAddress.Any, 8080);
		}
		
		/// <summary>
		/// Logs a message with the specified log level, adding visual spacing for readability
		/// </summary>
		/// <param name="_message"></param>
		/// <param name="_logLevel"></param>
		public static void TriggerLog(string _message, LogLevel _logLevel = LogLevel.Information)
		{
			_logger.Log(_logLevel, "\n\n\n\n[{Level}]\n\n[{Time}]\n\n[{Message}]\n\n\n\n", _logLevel.ToString(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), _message);
		}
        
        
        
        #region Get Server Functions
        
        
        /// <summary>
        /// Gets the display name of this server instance
        /// </summary>
        /// <returns>The server's display name</returns>
        public static string GetServerDisplayName()
        {
            return config.GetServerDisplayName();
        }
        
        /// <summary>
        /// Gets the unique identifier for this server instance
        /// </summary>
        /// <returns>The server's GUID</returns>
        public static Guid GetServerGUID()
        {
            return config.GetServerID();
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static string GetServerGUIDString()
        {
            return config.GetServerID().ToString();
        }


        #endregion
        
        
	}
}



