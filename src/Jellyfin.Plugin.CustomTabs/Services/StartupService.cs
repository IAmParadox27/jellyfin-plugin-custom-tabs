using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Jellyfin.Plugin.CustomTabs.Helpers;
using Jellyfin.Plugin.CustomTabs.JellyfinVersionSpecific;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CustomTabs.Services
{
    public class StartupService : IScheduledTask
    {
        public string Name => "Custom Tabs Startup";

        public string Key => "Jellyfin.Plugin.CustomTabs.Startup";
        
        public string Description => "Startup Service for Custom Tabs";
        
        public string Category => "Startup Services";

        private readonly ILogger<CustomTabsPlugin> m_logger;

        public StartupService(ILogger<CustomTabsPlugin> logger)
        {
            m_logger = logger;
        }

        public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        {
            m_logger.LogInformation("CustomTabs Startup. Registering file transformations.");

            string callbackAssembly = GetType().Assembly.FullName!;
            string callbackClass = typeof(TransformationPatches).FullName!;
            object[] payloads =
            {
                new
                {
                    id = "dcaafb64-88de-4efa-b77b-ae0616291cbb",
                    fileNamePattern = "index.html",
                    callbackAssembly,
                    callbackClass,
                    callbackMethod = nameof(TransformationPatches.IndexHtml)
                },
                new
                {
                    id = "403e6374-7433-4137-b24f-2be01a14a90f",
                    fileNamePattern = "home-html\\..*\\.chunk\\.js",
                    callbackAssembly,
                    callbackClass,
                    callbackMethod = nameof(TransformationPatches.HomeHtmlChunk)
                }
            };

            Assembly? fileTransformationAssembly =
                AssemblyLoadContext.All.SelectMany(x => x.Assemblies).FirstOrDefault(x =>
                    x.FullName?.Contains(".FileTransformation") ?? false);
            MethodInfo? register = fileTransformationAssembly?
                .GetType("Jellyfin.Plugin.FileTransformation.PluginInterface")?
                .GetMethod("RegisterTransformation");
            if (register == null)
            {
                m_logger.LogWarning("CustomTabs: the File Transformation plugin wasn't found, so tabs can't be added. Install or update it.");
                return Task.CompletedTask;
            }

            // File Transformation takes a Newtonsoft JObject. Build it with the JObject type that File
            // Transformation itself was loaded with: a JObject from another copy of Newtonsoft.Json is a
            // different type to .NET and is refused ("Object of type JObject cannot be converted to type JObject").
            Type payloadType = register.GetParameters()[0].ParameterType;
            MethodInfo? parse = payloadType.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, new[] { typeof(string) });
            if (parse == null)
            {
                m_logger.LogError("CustomTabs: File Transformation's RegisterTransformation takes {Type}, which this version doesn't know how to build.", payloadType.FullName);
                return Task.CompletedTask;
            }

            foreach (object payload in payloads)
            {
                object? payloadObject = parse.Invoke(null, new object?[] { JsonSerializer.Serialize(payload) });
                register.Invoke(null, new[] { payloadObject });
            }

            m_logger.LogInformation("CustomTabs: registered {Count} file transformations.", payloads.Length);
            return Task.CompletedTask;
        }

        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() => StartupServiceHelper.GetDefaultTriggers();
    }
}