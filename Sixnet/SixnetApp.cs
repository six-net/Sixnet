// "Company © 2025. All rights reserved."

using System.Runtime;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Sixnet.App;
using Sixnet.Cache;
using Sixnet.Cache.Provider.Memory;
using Sixnet.Code;
using Sixnet.DependencyInjection;
using Sixnet.Development.Association;
using Sixnet.Development.Data;
using Sixnet.Development.Domain.Service;
using Sixnet.Development.Entity;
using Sixnet.Development.Events;
using Sixnet.Development.Message;
using Sixnet.Development.Repository;
using Sixnet.Development.Work;
using Sixnet.Diagnostics;
using Sixnet.Exceptions;
using Sixnet.Extensions;
using Sixnet.IO;
using Sixnet.Logging;
using Sixnet.Mapper;
using Sixnet.MQ;
using Sixnet.Net.Email;
using Sixnet.Net.Sms;
using Sixnet.Security.Authorization;
using Sixnet.Security.Cryptography;
using Sixnet.Security.Jwt;
using Sixnet.Serialization.Json;
using Sixnet.Threading.Locking;
using Sixnet.Validation;

namespace Sixnet
{
    /// <summary>
    /// Sixnet app
    /// </summary>
    public static class SixnetApp
    {
        #region Fields

        /// <summary>
        /// Default service collection
        /// </summary>
        static IServiceCollection _serviceCollection = null;

        /// <summary>
        /// Sixnet options
        /// </summary>
        static SixnetOptions _options = null;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the information about the currently running application
        /// </summary>
        public static SixnetApplicationInfo Current => SixnetApplication.Current;

        /// <summary>
        /// Gets the current application root path
        /// </summary>
        public static string RootPath => SixnetApplication.RootPath;

        /// <summary>
        /// Gets or sets the virtual path
        /// </summary>
        public static string VirtualPath => SixnetApplication.VirtualPath;

        /// <summary>
        /// Gets the current DI container
        /// </summary>
        public static ISixnetContainer Container { get; internal set; } = null;

        /// <summary>
        /// Gets the current service provider
        /// </summary>
        public static IServiceProvider ServiceProvider { get; internal set; } = null;

        #endregion

        #region Run

        /// <summary>
        /// Run application
        /// </summary>
        /// <param name="main"></param>
        /// <param name="options"></param>
        public static void Run(Action<string[]> main, SixnetOptions options = null)
        {
            options ??= new SixnetOptions();
            var host = Init(options);
            host?.Start();
            main?.Invoke(options?.Args);
            host?.StopAsync();
        }

        /// <summary>
        /// Run application
        /// </summary>
        /// <param name="main"></param>
        /// <param name="options"></param>
        public static async Task RunAsync(Action<string[]> main, SixnetOptions options = null)
        {
            options ??= new SixnetOptions();
            var host = Init(options);
            if (host != null)
            {
                await host.StartAsync();
            }

            main?.Invoke(options?.Args);

            if (host != null)
            {
                await host.StopAsync();
            }
        }

        /// <summary>
        /// Run application
        /// </summary>
        /// <param name="main"></param>
        /// <param name="configure"></param>
        public static void Run(Action<string[]> main, Action<SixnetOptions> configure)
        {
            var options = new SixnetOptions();
            configure?.Invoke(options);
            var host = Init(options);
            if (host != null)
            {
                host.Start();
            }

            main?.Invoke(options.Args);

            if (host != null)
            {
                host.StopAsync();
            }
        }

        /// <summary>
        /// Run application
        /// </summary>
        /// <param name="main"></param>
        /// <param name="configure"></param>
        public static async Task RunAsync(Action<string[]> main, Action<SixnetOptions> configure)
        {
            var options = new SixnetOptions();
            configure?.Invoke(options);
            var host = Init(options);
            if (host != null)
            {
                await host.StartAsync();
            }

            main?.Invoke(options.Args);

            if (host != null)
            {
                await host.StopAsync();
            }
        }

        #endregion

        #region Init

        /// <summary>
        /// Init core
        /// </summary>
        internal static IHost Init(SixnetOptions options)
        {
            if (options.HostBuilder == null)
            {
                SixnetLogger.LogInformation($"Init sixnet through new self host");
                var hostBuilder = Host.CreateDefaultBuilder(options.Args)
                    .UseServiceProviderFactory(new SixnetServiceProviderFactory(options));
                options.SetHostBuilder(hostBuilder);
                return hostBuilder.Build();
            }
            else
            {
                _ = Configure(options);
                return null;
            }
        }

        #endregion

        #region Configure

        /// <summary>
        /// Configure container
        /// </summary>
        /// <returns></returns>
        static IServiceCollection Configure(SixnetOptions options)
        {
            // Configure application
            SixnetApplication.Configure(options.InvokeConfigureApp);

            // Init services
            _serviceCollection = options.Services ?? new ServiceCollection();

            // Build service provider
            BuildServiceProvider(true);

            // Register default project service
            ConfigureProjectDefaultOptions(_serviceCollection, options);
            AddProjectDefaultService(_serviceCollection, options);

            // Build service provider
            BuildServiceProvider(true);

            // Init application
            SixnetApplication.Init();

            // Build service provider
            BuildServiceProvider(true);

            // Configure service
            options.InvokeConfigureService(_serviceCollection);

            // Container
            var container = SixnetApplication.Options.DIContainer ?? new SixnetDefaultServiceProviderContainer();
            if (_serviceCollection != null && container is not SixnetDefaultServiceProviderContainer)
            {
                container.AddService(_serviceCollection.ToArray());
            }
            Container = container;

            // Build service provider
            BuildServiceProvider(true);

            // Configurable
            SixnetApplication.ExecuteConfigurable();

            // Object mapper
            SixnetMapper.BuildMapper();

            // Data event
            SixnetEventBus.SubscribeDefaultDataEvent();

            // Event handler
            SixnetApplication.ExecuteEventHandlerConfigurable();

            // Assocation
            SixnetAssociationManager.ExecuteAssociationConfigurable();

            // Application life time
            RegisterApplicationLifetime(options);

            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();

            _options = options;

            return _serviceCollection;
        }

        #endregion

        #region Register service

        /// <summary>
        /// Register service.
        /// Use singleton lifetime by default
        /// </summary>
        /// <typeparam name="TService">Service type</typeparam>
        /// <typeparam name="TImplementation">Service implementation</typeparam>
        /// <param name="behaviors">Behaviors</param>
        public static void Register<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton, IEnumerable<Type> behaviors = null)
        {
            Register(typeof(TService), typeof(TImplementation), lifetime, behaviors);
        }

        /// <summary>
        /// Register service.
        /// Use singleton lifetime by default
        /// </summary>
        /// <param name="serviceType">Service type</param>
        /// <param name="implementationType">Service implementation type</param>
        /// <param name="lifetime">Life time(default:singleton)</param>
        /// <param name="behaviors">Behaviors</param>
        public static void Register(Type serviceType, Type implementationType, ServiceLifetime lifetime = ServiceLifetime.Singleton, IEnumerable<Type> behaviors = null)
        {
            Register(new SixnetServiceDescriptor(serviceType, implementationType, lifetime)
            {
                Behaviors = behaviors
            });
        }

        /// <summary>
        /// Register service
        /// </summary>
        /// <param name="serviceDescriptors">Service descriptors</param>
        public static void Register(params ServiceDescriptor[] serviceDescriptors)
        {
            if (!serviceDescriptors.IsNullOrEmpty())
            {
                foreach (var sd in serviceDescriptors)
                {
                    _serviceCollection.Add(sd);
                }
            }
        }

        #endregion

        #region Get service

        /// <summary>
        /// Get instance
        /// </summary>
        /// <typeparam name="TService">Service type</typeparam>
        /// <returns></returns>
        public static TService GetInstance<TService>()
        {
            return (TService)GetInstance(typeof(TService));
        }

        /// <summary>
        /// Get instance
        /// </summary>
        /// <param name="serviceType">Service type</param>
        /// <returns></returns>
        public static object GetInstance(Type serviceType)
        {
            return Container != null
                ? Container.GetService(serviceType)
                : GetDefaultInstance(serviceType);
        }

        /// <summary>
        /// Get added or default instance
        /// </summary>
        /// <typeparam name="TService">Service type</typeparam>
        /// <typeparam name="TDefault">Default service implementation</typeparam>
        /// <returns></returns>
        public static TService GetInstance<TService, TDefault>() where TDefault : TService, new()
        {
            var service = GetInstance<TService>();
            service ??= new TDefault();
            return service;
        }

        /// <summary>
        /// Get default instance
        /// </summary>
        /// <typeparam name="TService">Service type</typeparam>
        /// <returns></returns>
        internal static TService GetDefaultInstance<TService>()
        {
            var service = GetDefaultInstance(typeof(TService));
            return service == null ? default : (TService)service;
        }

        /// <summary>
        /// Get default service
        /// </summary>
        /// <param name="serviceType">Service type</param>
        /// <returns></returns>
        internal static object GetDefaultInstance(Type serviceType)
        {
            if (ServiceProvider != null && serviceType != null)
            {
                var service = ServiceProvider.GetService(serviceType);
                if (service == null && serviceType.IsClass && !serviceType.IsAbstract)
                {
                    service = ActivatorUtilities.GetServiceOrCreateInstance(ServiceProvider, serviceType);
                }
                return service;
            }
            return null;
        }

        #endregion

        #region Has service

        /// <summary>
        /// Determine whether has added the service
        /// </summary>
        /// <typeparam name="TService">Service type</typeparam>
        /// <returns>Return whether service has registered</returns>
        public static bool HasRegistered<TService>()
        {
            return Container?.HasService<TService>() ?? HasDefaultRegistered<TService>();
        }

        /// <summary>
        /// Whether added the service
        /// </summary>
        /// <typeparam name="TService">Service type</typeparam>
        /// <returns>Return whether the service is registered</returns>
        internal static bool HasDefaultRegistered<TService>()
        {
            return _serviceCollection?.Any(c => c.ServiceType == typeof(TService)) ?? false;
        }

        #endregion

        #region Repository

        /// <summary>
        /// Get repository
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public static ISixnetRepository<T> GetRepository<T>()
        {
            return GetInstance<ISixnetRepository<T>>();
        }

        #endregion

        #region Service provider

        /// <summary>
        /// Build service provider
        /// </summary>
        /// <returns>Service service provider</returns>
        internal static IServiceProvider BuildServiceProvider(bool refresh = false)
        {
            if (ServiceProvider == null || refresh)
            {
                ServiceProvider = null;
                if (Container != null && Container is not SixnetDefaultServiceProviderContainer)
                {
                    ServiceProvider = Container.BuildServiceProvider();
                }
                ServiceProvider ??= _serviceCollection?.BuildServiceProvider();
            }
            return ServiceProvider;
        }

        #endregion

        #region Options

        /// <summary>
        /// Registers a configuration instance which TOptions will bind against.
        /// </summary>
        /// <typeparam name="TOptions">The type of options being configured.</typeparam>
        /// <param name="configureBinder">Configure binder</param>
        /// <param name="configurationSectionKey">Configuration section key</param>
        public static void ConfigureOptions<TOptions>(string configurationSectionKey = "", Action<BinderOptions> configureBinder = null) where TOptions : class
        {
            var configuration = GetInstance<IConfiguration>() ?? throw new SixnetException("Not initialize configuration");
            configurationSectionKey ??= typeof(TOptions).Name;
            if (configureBinder == null)
            {
                _serviceCollection.Configure<TOptions>(configuration.GetSection(configurationSectionKey));
            }
            else
            {
                _serviceCollection.Configure<TOptions>(configuration.GetSection(configurationSectionKey), configureBinder);
            }
        }

        /// <summary>
        /// Get sixnet configuration section
        /// </summary>
        /// <param name="configurationSectionKey"></param>
        /// <returns></returns>
        public static IConfigurationSection GetSixnetConfigurationSection(string configurationSectionKey)
        {
            return GetSixnetConfigurationSection(GetInstance<IConfiguration>(), configurationSectionKey);
        }

        /// <summary>
        /// Get sixnet configuration section
        /// </summary>
        /// <param name="root"></param>
        /// <param name="configurationSectionKey"></param>
        /// <returns></returns>
        public static IConfigurationSection GetSixnetConfigurationSection(IConfiguration root, string configurationSectionKey)
        {
            if (string.IsNullOrWhiteSpace(configurationSectionKey))
            {
                return null;
            }
            return root?.GetSection(nameof(Sixnet))?.GetSection(configurationSectionKey);
        }

        /// <summary>
        /// Get options
        /// </summary>
        /// <typeparam name="TOptions"></typeparam>
        /// <param name="name">Options name</param>
        /// <param name="style">Options style</param>
        /// <returns></returns>
        public static TOptions GetOptions<TOptions>(string name, SixnetOptionsStyle? style = null) where TOptions : class
        {
            var optionsStyle = style ?? _options?.GetOptionsStyle(typeof(TOptions));

            TOptions currentOptions;
            switch (optionsStyle)
            {
                case SixnetOptionsStyle.Snapshot:
                    var optionsSnapshot = GetInstance<IOptionsSnapshot<TOptions>>();
                    currentOptions = string.IsNullOrWhiteSpace(name) ? optionsSnapshot?.Value : optionsSnapshot?.Get(name);
                    break;
                case SixnetOptionsStyle.Monitor:
                    var optionsModitor = GetInstance<IOptionsMonitor<TOptions>>();
                    currentOptions = string.IsNullOrWhiteSpace(name) ? optionsModitor?.CurrentValue : optionsModitor?.Get(name);
                    break;
                default:
                    var optionsConstant = GetInstance<IOptions<TOptions>>();
                    currentOptions = optionsConstant?.Value;
                    break;
            }
            return currentOptions;
        }

        /// <summary>
        /// Get options
        /// </summary>
        /// <typeparam name="TOptions"></typeparam>
        /// <param name="style">Options style</param>
        /// <returns></returns>
        public static TOptions GetOptions<TOptions>(SixnetOptionsStyle? style = null) where TOptions : class
        {
            return GetOptions<TOptions>(string.Empty, style);
        }

        /// <summary>
        /// Configure project default options
        /// </summary>
        /// <param name="services"></param>
        /// <param name="sixnetOptions"></param>
        static void ConfigureProjectDefaultOptions(IServiceCollection services, SixnetOptions sixnetOptions)
        {
            // File
            services.ConfigureIfNotNull<SixnetFileOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.File)));
            // Rsa key
            services.ConfigureIfNotNull<SixnetRsaOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Rsa)));
            // Database
            services.ConfigureIfNotNull<SixnetDataOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Data)));
            // Cache
            services.ConfigureIfNotNull<SixnetCacheOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Cache)));
            // Email
            services.ConfigureIfNotNull<SixnetEmailOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Email)));
            // Sms
            services.ConfigureIfNotNull<SixnetSmsOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Sms)));
            // Message
            services.ConfigureIfNotNull<SixnetMessageOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Message)));
            // Message queue
            services.ConfigureIfNotNull<SixnetMessageQueueOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.MessageQueue)));
            // Json serialization
            services.ConfigureIfNotNull<SixnetJsonSerializationOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Json)));
            // Validation
            services.ConfigureIfNotNull<SixnetValidationOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Validation)));
            // Authorization
            services.ConfigureIfNotNull<SixnetAuthorizationOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Authorization)));
            // Authentication
            services.ConfigureIfNotNull<SixnetJwtOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Jwt)));
            // UnitOfWork
            services.ConfigureIfNotNull<SixnetUnitOfWorkOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.UnitOfWork)));
            // Logging
            services.ConfigureIfNotNull<SixnetLoggingOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Logging)));
            // Entity
            services.ConfigureIfNotNull<SixnetEntityOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Entity)));
            // Enum
            services.ConfigureIfNotNull<SixnetEnumOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Enum)));
            // Lock
            services.ConfigureIfNotNull<SixnetLockOptions>(GetSixnetConfigurationSection(nameof(SixnetConfiguration.Lock)));

            // Post config options
            services.PostConfigureIfNotNull<SixnetFileOptions>(sixnetOptions.InvokeConfigureFile);
            services.PostConfigureIfNotNull<SixnetRsaOptions>(sixnetOptions.InvokeConfigureRSA);
            services.PostConfigureIfNotNull<SixnetEmailOptions>(sixnetOptions.InvokeConfigureEmail);
            services.PostConfigureIfNotNull<SixnetSmsOptions>(sixnetOptions.InvokeConfigureSms);
            services.PostConfigureIfNotNull<SixnetMessageOptions>(sixnetOptions.InvokeConfigureMessage);
            services.PostConfigureIfNotNull<SixnetDataOptions>((options) =>
            {
                sixnetOptions.InvokeConfigureData(options);
                if (!options.Servers.IsNullOrEmpty())
                {
                    foreach (var server in options.Servers)
                    {
                        if (server.Encrypt)
                        {
                            server.ConnectionString = options.DecryptDatabaseConnectionString(server);
                        }
                    }
                }
            });
            services.PostConfigureIfNotNull<SixnetMessageQueueOptions>(sixnetOptions.InvokeConfigureMessageQueue);
            services.PostConfigureIfNotNull<SixnetJsonSerializationOptions>(sixnetOptions.InvokeConfigureJson);
            services.PostConfigureIfNotNull<SixnetValidationOptions>(sixnetOptions.InvokeConfigureValidation);
            services.PostConfigureIfNotNull<SixnetCacheOptions>((options) =>
            {
                options.AddCacheProvider(SixnetCacheServerType.InMemory, new MemoryProvider());
                sixnetOptions.InvokeConfigureCache(options);
            });
            services.PostConfigureIfNotNull<SixnetAuthorizationOptions>(sixnetOptions.InvokeConfigureAuthorization);
            services.PostConfigureIfNotNull<SixnetJwtOptions>(sixnetOptions.InvokeConfigureJwt);
            services.PostConfigureIfNotNull<SixnetUnitOfWorkOptions>(sixnetOptions.InvokeConfigureUnitOfWork);
            services.PostConfigureIfNotNull<SixnetLoggingOptions>(sixnetOptions.InvokeConfigureLogging);
            services.PostConfigureIfNotNull<SixnetEntityOptions>(sixnetOptions.InvokeConfigureEntity);
            services.PostConfigureIfNotNull<SixnetEnumOptions>(sixnetOptions.InvokeConfigureEnum);
            services.PostConfigureIfNotNull<SixnetLockOptions>(sixnetOptions.InvokeConfigureLock);
        }

        #endregion

        #region Project service

        /// <summary>
        /// Add project service
        /// </summary>
        /// <param name="serviceType"></param>
        /// <param name="implementationType"></param>
        internal static void AddProjectService(Type serviceType, Type implementationType)
        {
            if (serviceType != null
                && implementationType != null
                && (SixnetApplication.Options?.RegisterDefaultService ?? false))
            {
                _serviceCollection.Add(new SixnetServiceDescriptor(serviceType, implementationType, ServiceLifetime.Singleton));
            }
        }

        /// <summary>
        /// Register ddefault project service
        /// </summary>
        /// <param name="services">Service collection</param>
        static void AddProjectDefaultService(IServiceCollection services, SixnetOptions sixnetOptions)
        {
            services.AddSingleton<ISixnetMessageProvider, SixnetDefaultMessageProvider>();
            services.AddSingleton(typeof(ISixnetDataAccess<>), typeof(SixnetDefaultDataAccess<>));
            services.AddSingleton(typeof(ISixnetRepository<>), typeof(SixnetDefaultRepository<>));
            services.AddSingleton(typeof(ISixnetCommandService<>), typeof(SixnetBaseCommandService<>));
            services.AddSingleton(typeof(ISixnetQueryService<>), typeof(SixnetBaseQueryService<>));
            services.AddSingleton(typeof(ISixnetDefaultAssociatedDataProvider<,>), typeof(SixnetDefaultAssociatedDataProvider<,>));
            services.AddSixnetLocalization(options =>
            {
                sixnetOptions?.InvokeConfigureLocalization(options);
            });
        }

        #endregion

        #region Application lifetime

        /// <summary>
        /// Register application life time
        /// </summary>
        /// <param name="options"></param>
        internal static void RegisterApplicationLifetime(SixnetOptions options)
        {
            var lifeTime = GetInstance<IHostApplicationLifetime>();
            if (lifeTime != null)
            {
                lifeTime.ApplicationStarted.Register(() =>
                {
                    SixnetLogger.LogInformation($"Application:{SixnetApplication.Current?.Title} is started");

                    if (options.TraceFrameworkLog)
                    {
                        SixnetSwitches.TraceFramework();
                    }
                    if (!options.NotAutoInitEntityValidation)
                    {
                        SixnetEntityManager.InitAllEntityValidation();
                    }

                    // Custom application started
                    options.ApplicationStarted(options);

                    if (!options.NotAutoExecuteInitializable)
                    {
                        SixnetApplication.ExecuteInitializable();
                    }
                    if (!options.NotAutoInitEntityId)
                    {
                        SixnetObjectIdHelper.InitAppObjectIds();
                    }
                });

                lifeTime.ApplicationStopping.Register(() =>
                {
                    SixnetLogger.LogInformation($"Application:{SixnetApplication.Current?.Title} is stopping");

                    options.ApplicationStopping(options);
                });

                lifeTime.ApplicationStopped.Register(() =>
                {
                    SixnetLogger.LogInformation($"Application:{SixnetApplication.Current?.Title} is stopped");

                    options.ApplicationStopped(options);
                });
            }
        }

        #endregion
    }
}
