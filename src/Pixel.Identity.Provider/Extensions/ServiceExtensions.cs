using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using McMaster.NETCore.Plugins;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pixel.Identity.Core.Plugins;

namespace Pixel.Identity.Provider.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection ConfigureHttpLogging(this IServiceCollection services, IConfiguration configuration)
        {
            return services.AddHttpLogging(logging =>
            {
                logging.LoggingFields = HttpLoggingFields.All;
                logging.RequestHeaders.Add("Referer");
                logging.RequestHeaders.Add("Origin");
                logging.RequestHeaders.Add("X-Forwarded-For");
                logging.RequestHeaders.Add("X-Forwarded-Host");
                logging.RequestHeaders.Add("X-Forwarded-Proto");
                logging.RequestHeaders.Add("Upgrade-Insecure-Requests");
                logging.RequestHeaders.Add("Sec-Fetch-Site");
                logging.RequestHeaders.Add("Sec-Fetch-Mode");
                logging.RequestHeaders.Add("Sec-Fetch-Dest");
                logging.RequestHeaders.Add("Access-Control-Request-Method");
                logging.RequestHeaders.Add("Access-Control-Request-Headers");
                logging.ResponseHeaders.Add("Access-Control-Allow-Origin");
                logging.ResponseHeaders.Add("Access-Control-Allow-Methods");
                logging.ResponseHeaders.Add("Access-Control-Request-Headers");
                logging.ResponseHeaders.Add("Access-Control-Allow-Credentials");
                logging.ResponseHeaders.Add("Access-Control-Max-Age");
                logging.MediaTypeOptions.AddText("application/javascript");
                logging.RequestBodyLogLimit = 4096;
                logging.ResponseBodyLogLimit = 4096;
            });
        }

        /// <summary>
        /// Load a service plugin from plugins directory and invoke the configure callback on each matching plugin type.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="services"></param>
        /// <param name="plugin"></param>
        /// <param name="configure"></param>
        /// <returns></returns>
        public static IServiceCollection AddPlugin<T>(this IServiceCollection services, Plugin plugin,
            Action<T, IServiceCollection> configure)
        {
            ArgumentNullException.ThrowIfNull(plugin);
            ArgumentNullException.ThrowIfNull(configure);

            if (string.IsNullOrWhiteSpace(plugin.Name) ||
                plugin.Name.Contains("..", StringComparison.Ordinal) ||
                Path.GetFileName(plugin.Name) != plugin.Name)
            {
                throw new InvalidOperationException($"Plugin name '{plugin.Name}' is invalid.");
            }

            var normalizedPath = (plugin.Path ?? string.Empty)
                .Replace('\\', Path.DirectorySeparatorChar)
                .Replace('/', Path.DirectorySeparatorChar);
            if (Path.IsPathRooted(normalizedPath))
            {
                throw new InvalidOperationException(
                    $"Plugin path '{plugin.Path}' for plugin '{plugin.Name}' must be relative to the application base directory.");
            }

            var baseDirectory = Path.GetFullPath(AppContext.BaseDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var pluginsDirectory = Path.GetFullPath(Path.Combine(baseDirectory, normalizedPath, plugin.Name));
            var pathComparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!pluginsDirectory.StartsWith(baseDirectory, pathComparison))
            {
                throw new InvalidOperationException(
                    $"Plugin path '{plugin.Path}' for plugin '{plugin.Name}' resolves outside the application base directory.");
            }

            if (!Directory.Exists(pluginsDirectory))
            {
                throw new DirectoryNotFoundException(
                    $"Plugin directory '{pluginsDirectory}' for plugin '{plugin.Name}' was not found.");
            }

            var matchingFiles = Directory.GetFiles(pluginsDirectory, "*.dll")
                .Where(f => Path.GetFileNameWithoutExtension(f).Equals(plugin.Name, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (matchingFiles.Length != 1)
            {
                throw new FileNotFoundException(
                    $"Expected a single assembly named '{plugin.Name}.dll' in '{pluginsDirectory}', but found {matchingFiles.Length}.");
            }

            var loader = PluginLoader.CreateFromAssemblyFile(matchingFiles[0], c => { c.PreferSharedTypes = true; });
            try
            {
                var pluginTypes = loader.LoadDefaultAssembly().GetTypes()
                    .Where(t => typeof(T).IsAssignableFrom(t) && !t.IsAbstract)
                    .ToArray();
                if (pluginTypes.Length == 0)
                {
                    throw new InvalidOperationException(
                        $"Plugin assembly '{matchingFiles[0]}' does not contain any non-abstract implementation of '{typeof(T).FullName}'.");
                }

                foreach (var type in pluginTypes)
                {
                    var servicePlugin = (T)(Activator.CreateInstance(type)
                        ?? throw new InvalidOperationException($"Failed to create instance of plugin type '{type.FullName}'."));
                    configure(servicePlugin, services);
                }

                services.AddSingleton<IHostedService>(_ => new PluginLoaderLifetime(loader));
            }
            catch
            {
                loader.Dispose();
                throw;
            }

            return services;
        }

        private sealed class PluginLoaderLifetime : IHostedService, IDisposable
        {
            private readonly PluginLoader _loader;

            public PluginLoaderLifetime(PluginLoader loader)
            {
                _loader = loader;
            }

            public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public void Dispose() => _loader.Dispose();
        }
    }
}
