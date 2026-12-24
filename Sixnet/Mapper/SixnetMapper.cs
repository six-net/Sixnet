// "Company © 2025. All rights reserved."

using System.Collections;
using System.Threading.Tasks;
using AutoMapper;
using Sixnet.App;
using Sixnet.Development.Association;
using Sixnet.Exceptions;

namespace Sixnet.Mapper
{
    /// <summary>
    /// Sixnet mapper
    /// </summary>
    public static class SixnetMapper
    {
        /// <summary>
        /// Global mapper configuration action
        /// </summary>
        static Action<IMapperConfigurationExpression> GlobalMapperConfigurationAction;

        /// <summary>
        /// Get or set current object mapper
        /// </summary>
        public static ISixnetMapper Current { get; internal set; }

        /// <summary>
        /// Configure map
        /// </summary>
        /// <param name="configureAction">Configure action</param>
        /// <returns></returns>
        public static void ConfigureMap(Action<IMapperConfigurationExpression> configureAction)
        {
            if (configureAction != null)
            {
                GlobalMapperConfigurationAction += configureAction;
            }
        }

        /// <summary>
        /// build mapper
        /// </summary>
        /// <returns></returns>
        public static ISixnetMapper BuildMapper()
        {
            if (Current == null || Current is ConventionMapper)
            {
                var mapperBuilder = SixnetApplication.Options.MapperBuilder;
                mapperBuilder ??= new ConventionMapperBuilder();
                mapperBuilder.ConfigureMap(GlobalMapperConfigurationAction);
                Current = mapperBuilder.CreateMapper();
            }
            return Current;
        }

        /// <summary>
        /// Set mapper
        /// </summary>
        /// <param name="mapper">Mapper</param>
        public static void SetMapper(ISixnetMapper mapper)
        {
            if (mapper == null)
            {
                throw new ArgumentNullException(nameof(mapper));
            }
            Current = mapper;
        }

        /// <summary>
        /// Convert object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="associationLoadable">Association loadable</param>
        /// <returns>Return the target data object</returns>
        public static TTarget MapTo<TTarget>(object source, ISixnetAssociationLoadable associationLoadable)
        {
            if (source == null)
            {
                return default;
            }
            var targetType = typeof(TTarget);
            if (targetType.IsAssignableFrom(source.GetType()))
            {
                return (TTarget)source;
            }
            if (Current == null)
            {
                throw new SixnetException($"{nameof(Current)} mapper is not initialized");
            }
            var targetData = Current.MapTo<TTarget>(source);
            LoadMapAssociatedDatas(targetData, associationLoadable);
            return targetData;
        }

        /// <summary>
        /// Convert object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="needLoadedPropertyNames">Need loaded property names</param>
        /// <returns>Return the target data object</returns>
        public static TTarget MapTo<TTarget>(object source, params string[] needLoadedPropertyNames)
        {
            ISixnetAssociationLoadable associationLoadable = null;
            if (!needLoadedPropertyNames.IsNullOrEmpty())
            {
                associationLoadable = new SixnetAssociationLoadable();
                associationLoadable.Need(needLoadedPropertyNames);
            }
            return MapTo<TTarget>(source, associationLoadable);
        }

        /// <summary>
        /// Convert object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="associationLoadable">Association loadable</param>
        /// <returns>Return the target data object</returns>
        public static async Task<TTarget> MapToAsync<TTarget>(object source, ISixnetAssociationLoadable associationLoadable)
        {
            if (source == null)
            {
                return default;
            }
            var targetType = typeof(TTarget);
            if (targetType.IsAssignableFrom(source.GetType()))
            {
                return (TTarget)source;
            }
            if (Current == null)
            {
                throw new SixnetException($"{nameof(Current)} mapper is not initialized");
            }
            var targetData = Current.MapTo<TTarget>(source);
            await LoadMapAssociatedDatasAsync(targetData, associationLoadable).ConfigureAwait(false);
            return targetData;
        }

        /// <summary>
        /// Convert object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="needLoadedPropertyNames">Need loaded property names</param>
        /// <returns>Return the target data object</returns>
        public static async Task<TTarget> MapToAsync<TTarget>(object source, params string[] needLoadedPropertyNames)
        {
            ISixnetAssociationLoadable associationLoadable = null;
            if (!needLoadedPropertyNames.IsNullOrEmpty())
            {
                associationLoadable = new SixnetAssociationLoadable();
                associationLoadable.Need(needLoadedPropertyNames);
            }
            return await MapToAsync<TTarget>(source, associationLoadable).ConfigureAwait(false);
        }

        /// <summary>
        /// Convert object
        /// </summary>
        /// <param name="targetType">Target type</param>
        /// <param name="source">Souce object</param>
        /// <returns>Return a target object</returns>
        public static object MapTo(Type targetType, object source)
        {
            var sourceType = source?.GetType();
            if (sourceType == null)
            {
                return null;
            }
            if (targetType.IsAssignableFrom(sourceType))
            {
                return source;
            }
            if (Current == null)
            {
                throw new SixnetException($"{nameof(Current)} mapper is not initialized");
            }
            return Current.MapTo(targetType, source);
        }

        static SixnetLoadAssociatedDataInfo GetLoadMapAssociatedDatasInfo<TTarget>(TTarget data, ISixnetAssociationLoadable associationLoadable)
        {
            if (data == null || associationLoadable == null)
            {
                return null;
            }
            var sourceDataType = typeof(TTarget);
            IEnumerable sourceDatas = null;
            if (sourceDataType != typeof(string) && data is IEnumerable datas)
            {
                sourceDatas = datas;
                foreach (var value in datas)
                {
                    if (value != null)
                    {
                        sourceDataType = value.GetType();
                        break;
                    }
                }
            }
            else
            {
                sourceDatas = new List<TTarget>() { data };
            }
            return new SixnetLoadAssociatedDataInfo()
            {
                Loadable = associationLoadable,
                SourceDatas = sourceDatas,
                SourceDataType = sourceDataType
            };
        }

        static void LoadMapAssociatedDatas<TTarget>(TTarget data, ISixnetAssociationLoadable associationLoadable)
        {
            var loadInfo = GetLoadMapAssociatedDatasInfo(data, associationLoadable);
            if (loadInfo == null)
            {
                return;
            }
            SixnetAssociationManager.LoadDatas(loadInfo);
        }

        static async Task LoadMapAssociatedDatasAsync<TTarget>(TTarget data, ISixnetAssociationLoadable associationLoadable)
        {
            var loadInfo = GetLoadMapAssociatedDatasInfo(data, associationLoadable);
            if (loadInfo == null)
            {
                return;
            }
            await SixnetAssociationManager.LoadDatasAsync(loadInfo).ConfigureAwait(false);
        }
    }
}
