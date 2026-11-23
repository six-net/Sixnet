// "Company © 2025. All rights reserved."

using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Sixnet.DependencyInjection;
using Sixnet.Development.Events;
using Sixnet.Environments;
using Sixnet.Exceptions;
using Sixnet.Logging;
using Sixnet.Model;

namespace Sixnet.App
{
    /// <summary>
    /// Defines application manager
    /// </summary>
    public static class SixnetApplication
    {
        #region Constructor

        static SixnetApplication()
        {
            Current = GetCurrentApplicationInfo();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Convention file name patterns
        /// </summary>
        static readonly List<string> _conventionFileNamePatterns = new()
        {
            @"\.Modules\.",
            @"\.Module\."
        };

        /// <summary>
        /// Initializable models
        /// </summary>
        static List<ISixnetInitializable> _initializableModels = null;

        /// <summary>
        /// Config models
        /// </summary>
        static List<ISixnetConfigurable> _configModels = null;

        /// <summary>
        /// Event handler types
        /// </summary>
        static List<Type> _eventHandlerTypes = null;

        /// <summary>
        /// Default application options
        /// </summary>
        internal static SixnetApplicationOptions Options = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the information about the currently running application
        /// </summary>
        public static SixnetApplicationInfo Current { get; internal set; }

        /// <summary>
        /// Gets the current application root path
        /// </summary>
        public static readonly string RootPath = GetRootPath();

        /// <summary>
        /// Gets or sets the virtual path
        /// </summary>
        public static string VirtualPath => Options.VirtualPath;

        #endregion

        #region Methods

        /// <summary>
        /// Configure application
        /// </summary>
        /// <param name="configure">Configure application</param>
        internal static void Configure(Action<SixnetApplicationOptions> configure = null)
        {
            configure?.Invoke(Options);
        }

        /// <summary>
        /// Init application
        /// </summary>
        internal static void Init()
        {
            SixnetApplicationInitializer.Init();
        }

        /// <summary>
        /// Get the current application root path
        /// </summary>
        /// <returns>Return directory path</returns>
        internal static string GetRootPath()
        {
            var appPath = Path.GetDirectoryName(Assembly.GetEntryAssembly().Location);
            return appPath;
        }

        /// <summary>
        /// Get the code root path
        /// </summary>
        /// <returns></returns>
        internal static string GetCodeRootPath()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        /// <summary>
        /// Get current application info
        /// </summary>
        /// <returns></returns>
        internal static SixnetApplicationInfo GetCurrentApplicationInfo()
        {
            var entryAssembly = Assembly.GetEntryAssembly();
            var assemblyName = entryAssembly.GetName().Name;
            return new SixnetApplicationInfo()
            {
                Code = "",
                Name = assemblyName,
                Title = assemblyName,
                Type = SixnetApplicationType.Unknown,
                Version = FileVersionInfo.GetVersionInfo(entryAssembly.Location).FileVersion,
                MachineName = SixnetEnvironment.GetMachineName(),

            };
        }

        /// <summary>
        /// Get the matched files
        /// </summary>
        /// <returns></returns>
        internal static IEnumerable<FileInfo> GetMatchedFiles()
        {
            return FilterFiles(new DirectoryInfo(GetCodeRootPath()).GetFiles("*.dll", Options.FileMatchOptions.FileSearchOption));
        }

        /// <summary>
        /// Get all convention types
        /// </summary>
        /// <returns></returns>
        internal static IEnumerable<Type> GetAllConventionTypes()
        {
            var entryAssembly = Assembly.GetEntryAssembly();
            IEnumerable<Type> allTypes = entryAssembly.GetTypes();
            var files = GetMatchedFiles();
            if (!files.IsNullOrEmpty())
            {
                foreach (var file in files)
                {
                    try
                    {
                        var fileAssembly = Assembly.LoadFrom(file.FullName);
                        if (fileAssembly != null && fileAssembly.FullName != entryAssembly.FullName)
                        {
                            allTypes = allTypes.Union(fileAssembly.GetTypes());
                        }
                    }
                    catch (Exception ex)
                    {
                        SixnetLogger.LogError(typeof(SixnetApplication).FullName, SixnetLogEvents.Application.LoadAssemblyFailure, ex, ex.Message);
                    }
                }
            }
            return allTypes;
        }

        /// <summary>
        /// Filter files
        /// </summary>
        /// <param name="originalFiles">Original files</param>
        /// <param name="options">Application options</param>
        /// <returns></returns>
        internal static IEnumerable<FileInfo> FilterFiles(IEnumerable<FileInfo> originalFiles, SixnetApplicationOptions options = null)
        {
            if (originalFiles.IsNullOrEmpty())
            {
                return Array.Empty<FileInfo>();
            }
            options ??= Options;
            var fileMatchOptions = options.FileMatchOptions;
            return originalFiles.Where(c =>
            {
                var matched = fileMatchOptions.FileMatchPattern switch
                {
                    SixnetFileMatchPattern.None => true,
                    SixnetFileMatchPattern.FileNamePrefix => fileMatchOptions.FileNameKeywords?.Any(rn => c.Name.StartsWith(rn, StringComparison.OrdinalIgnoreCase)) ?? false,
                    SixnetFileMatchPattern.FileNameSuffix => fileMatchOptions.FileNameKeywords?.Any(rn => c.Name.EndsWith(rn, StringComparison.OrdinalIgnoreCase)) ?? false,
                    SixnetFileMatchPattern.IncludeFileName => fileMatchOptions.FileNameKeywords?.Any(kw => c.Name.Contains(kw)) ?? false,
                    SixnetFileMatchPattern.ExcludeFileName => !(fileMatchOptions.FileNameKeywords?.Any(kw => c.Name.Contains(kw)) ?? false),
                    SixnetFileMatchPattern.IncludeByRegex => new Regex(fileMatchOptions.RegexExpression, RegexOptions.IgnoreCase).IsMatch(c.FullName),
                    SixnetFileMatchPattern.ExcludeByRegex => !new Regex(fileMatchOptions.RegexExpression, RegexOptions.IgnoreCase).IsMatch(c.FullName),
                    SixnetFileMatchPattern.Convention => new Regex($@"^{GetCodeRootPath().Replace(@"\", @"\\")}.*({string.Join("|", _conventionFileNamePatterns.Union(Options.FileMatchOptions.FileRegexPatterns ?? new List<string>(0)))}).*$", RegexOptions.IgnoreCase).IsMatch(c.FullName),
                    _ => true
                };
                return matched;
            });
        }

        /// <summary>
        /// Add initializable modele
        /// </summary>
        /// <param name="model"></param>
        internal static void AddInitializable(ISixnetInitializable model)
        {
            if (model != null)
            {
                _initializableModels ??= new List<ISixnetInitializable>();
                _initializableModels.Add(model);
            }
        }

        /// <summary>
        /// Execute initializable
        /// </summary>
        internal static void ExecuteInitializable()
        {
            if (!_initializableModels.IsNullOrEmpty())
            {
                foreach (var initializable in _initializableModels)
                {
                    initializable?.Init();
                }
                _initializableModels?.Clear();
                _initializableModels = null;
            }
        }

        /// <summary>
        /// Add Configurable model
        /// <param name="configurable"></param>
        internal static void AddConfigurable(ISixnetConfigurable configurable)
        {
            if (configurable != null)
            {
                _configModels ??= new List<ISixnetConfigurable>();
                _configModels.Add(configurable);
            }
        }

        /// <summary>
        /// Execute configurable
        /// </summary>
        internal static void ExecuteConfigurable()
        {
            if (!_configModels.IsNullOrEmpty())
            {
                foreach (var configurable in _configModels)
                {
                    configurable?.Configure();
                }
                _configModels?.Clear();
                _configModels = null;
            }
        }

        /// <summary>
        /// Add event handler configurable
        /// </summary>
        internal static void AddEventHandlerConfigurable(Type eventHandlerType)
        {
            if (eventHandlerType != null)
            {
                _eventHandlerTypes ??= [];
                _eventHandlerTypes.Add(eventHandlerType);
            }
        }

        /// <summary>
        /// Execute event handler configurable
        /// </summary>
        internal static void ExecuteEventHandlerConfigurable()
        {
            if (_eventHandlerTypes?.IsNullOrEmpty() ?? true)
            {
                return;
            }
            var _eventHandlerContractType = typeof(ISixnetEventHandler);
            foreach (var eventHandlerType in _eventHandlerTypes)
            {
                var classAttributes = eventHandlerType.GetCustomAttributes(false);
                foreach (var classAttr in classAttributes)
                {
                    var eventHandler = SixnetContainer.GetInstance(eventHandlerType);
                    SixnetThrower.ThrowSixnetExceptionIf(eventHandler == null, $"Can not resolve {eventHandlerType}");
                    var classAttrType = classAttr.GetType();
                    if (classAttrType.IsGenericType
                        && classAttrType.GetGenericTypeDefinition() == typeof(SixnetEventHandlerAttribute<>)
                        && classAttr is ISixnetEventHandlerAttribute eventHandlerAttr)
                    {
                        SixnetEventBus.Subscribe(classAttrType.GenericTypeArguments[0], eventHandler as ISixnetEventHandler, options =>
                        {
                            options.Async = eventHandlerAttr.Async;
                            options.TriggerTime = eventHandlerAttr.TriggerTime;
                        });
                    }
                }

                var methods = eventHandlerType.GetMethods(BindingFlags.Instance | BindingFlags.Public);
                foreach (var method in methods)
                {
                    var methodAttributes = method.GetCustomAttributes(false);
                    foreach (var methodAttr in methodAttributes)
                    {
                        var methodAttrType = methodAttr.GetType();
                        if (methodAttrType.IsGenericType
                            && methodAttrType.GetGenericTypeDefinition() == typeof(SixnetEventHandlerAttribute<>)
                            && methodAttr is ISixnetEventHandlerAttribute eventHandlerAttr)
                        {
                            SixnetEventBus.Subscribe(methodAttrType.GenericTypeArguments[0], eventHandlerType, method.Name, options =>
                            {
                                options.Async = eventHandlerAttr.Async;
                                options.TriggerTime = eventHandlerAttr.TriggerTime;
                            });
                        }
                    }
                }
            }
            _eventHandlerTypes = null;
        }

        #endregion
    }
}
