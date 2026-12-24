// "Company © 2025. All rights reserved."

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading.Tasks;
using Sixnet.Development.Association;
using Sixnet.Exceptions;
using Sixnet.Mapper;
using Sixnet.Serialization.Json;
using Sixnet.Validation;
using static Sixnet.Validation.SixnetValidationConstants;

namespace System
{
    /// <summary>
    /// Object extensions
    /// </summary>
    public static class SixnetObjectExtensions
    {
        #region Generate an object dictionary

        /// <summary>
        /// Generate an object dictionary
        /// </summary>
        /// <param name="value">Object</param>
        /// <returns>Return a dictionary</returns>
        public static Dictionary<string, object> ToObjectDictionary(this object value)
        {
            if (value == null)
            {
                return new Dictionary<string, object>(0);
            }
            if (value is Dictionary<string, object> valueDict)
            {
                return valueDict;
            }
            if (value is IEnumerable<KeyValuePair<string, object>> keyValuePairs)
            {
                return keyValuePairs.ToDictionary(c => c.Key, c => c.Value);
            }
            var nowPropertyCollection = TypeDescriptor.GetProperties(value);
            var valueDictionary = new Dictionary<string, object>(nowPropertyCollection.Count);
            foreach (PropertyDescriptor ps in nowPropertyCollection)
            {
                valueDictionary.Add(ps.Name, ps.GetValue(value));
            }
            return valueDictionary;
        }

        /// <summary>
        /// Generate a dynamic dictionary
        /// </summary>
        /// <param name="value">value</param>
        /// <returns></returns>
        public static Dictionary<string, dynamic> ToDynamicDictionary(this object value)
        {
            if (value == null)
            {
                return new Dictionary<string, dynamic>(0);
            }
            if (value is Dictionary<string, dynamic> valueDict)
            {
                return valueDict;
            }
            if (value is IEnumerable<KeyValuePair<string, dynamic>> keyValuePairs)
            {
                return keyValuePairs.ToDictionary(c => c.Key, c => c.Value);
            }
            var nowPropertyCollection = TypeDescriptor.GetProperties(value);
            var valueDictionary = new Dictionary<string, dynamic>(nowPropertyCollection.Count);
            foreach (PropertyDescriptor ps in nowPropertyCollection)
            {
                valueDictionary.Add(ps.Name, ps.GetValue(value));
            }
            return valueDictionary;
        }

        /// <summary>
        /// Generate a string dictionary
        /// </summary>
        /// <param name="value">Object</param>
        /// <returns>Return the dictionary value</returns>
        public static Dictionary<string, string> ToStringDictionary(this object value)
        {
            if (value == null)
            {
                return new Dictionary<string, string>(0);
            }
            var nowPropertyCollection = TypeDescriptor.GetProperties(value);
            var valueDictionary = new Dictionary<string, string>(nowPropertyCollection.Count);
            foreach (PropertyDescriptor ps in nowPropertyCollection)
            {
                valueDictionary.Add(ps.Name, ps.GetValue(value)?.ToString() ?? string.Empty);
            }
            return valueDictionary;
        }

        #endregion

        #region Get a string by an object

        /// <summary>
        /// Get a string by an object
        /// Return string.Empty if data is null
        /// </summary>
        /// <param name="data">Object</param>
        /// <returns>Return the string value</returns>
        public static string ToNullableString(this object data)
        {
            return data?.ToString() ?? string.Empty;
        }

        #endregion

        #region Map object

        /// <summary>
        /// Map an object to an other object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="associationLoadable">Association loadable</param>
        /// <returns>Return the target object</returns>
        public static TTarget MapTo<TTarget>(this object source, ISixnetAssociationLoadable associationLoadable)
        {
            return SixnetMapper.MapTo<TTarget>(source, associationLoadable);
        }

        /// <summary>
        /// Map an object to an other object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="needLoadedPropertyNames">Need loaded property names</param>
        /// <returns>Return the target object</returns>
        public static TTarget MapTo<TTarget>(this object source, params string[] needLoadedPropertyNames)
        {
            return SixnetMapper.MapTo<TTarget>(source, needLoadedPropertyNames);
        }

        /// <summary>
        /// Map an object to an other object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="associationLoadable">Association loadable</param>
        /// <returns>Return the target object</returns>
        public static Task<TTarget> MapToAsync<TTarget>(this object source, ISixnetAssociationLoadable associationLoadable)
        {
            return SixnetMapper.MapToAsync<TTarget>(source, associationLoadable);
        }

        /// <summary>
        /// Map an object to an other object
        /// </summary>
        /// <typeparam name="TTarget">Target data type</typeparam>
        /// <param name="source">Source object</param>
        /// <param name="needLoadedPropertyNames">Need loaded property names</param>
        /// <returns>Return the target object</returns>
        public static Task<TTarget> MapToAsync<TTarget>(this object source, params string[] needLoadedPropertyNames)
        {
            return SixnetMapper.MapToAsync<TTarget>(source, needLoadedPropertyNames);
        }

        #endregion

        #region Convert object to Int32

        /// <summary>
        /// Convert object to Int32
        /// </summary>
        /// <param name="value">Object value</param>
        /// <returns>Return the int32 value</returns>
        public static int ToInt32(this object value)
        {
            int newIntValue = 0;
            if (value != null)
            {
                if (value is Guid guidValue)
                {
                    newIntValue = guidValue.GuidToInt32();
                }
                else
                {
                    int.TryParse(value.ToString(), out newIntValue);
                }
            }
            return newIntValue;
        }

        #endregion

        #region Convert object to int64

        /// <summary>
        /// convert object to int64
        /// </summary>
        /// <param name="value">Object value</param>
        /// <returns>Return the int64 value</returns>
        public static long ToInt64(this object value)
        {
            long newIntValue = 0;
            if (value != null)
            {
                if (value is Guid guidValue)
                {
                    newIntValue = guidValue.GuidToInt64();
                }
                else
                {
                    long.TryParse(value.ToString(), out newIntValue);
                }
            }
            return newIntValue;
        }

        #endregion

        #region Convert

        /// <summary>
        /// Convert data type
        /// </summary>
        /// <typeparam name="T">Target data type</typeparam>
        /// <param name="data">Data</param>
        /// <returns>Return the target data</returns>
        public static T ConvertTo<T>(this object data)
        {
            return ConvertTo(data, typeof(T));
        }

        /// <summary>
        /// Convert value type
        /// </summary>
        /// <param name="targetType">Target data type</param>
        /// <param name="value">Value</param>
        /// <returns>Return the targete data</returns>
        public static dynamic ConvertTo(this object value, Type targetType)
        {
            if (value == null || value.GetType() == typeof(DBNull))
            {
                return null;
            }
            if (targetType == null)
            {
                return value;
            }

            var underlyingType = targetType.GetRealValueType();
            if (underlyingType.IsInstanceOfType(value))
            {
                return value;
            }

            return Convert.ChangeType(value, underlyingType);
        }

        #endregion

        #region Validate

        /// <summary>
        /// Validate object
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="useCase"></param>
        public static void Validate(this object obj, string nullMsg = "", bool allowNull = false, string useCase = UseCaseNames.Domain)
        {
            SixnetThrower.ThrowArgNullIf(obj == null && !allowNull, string.IsNullOrEmpty(nullMsg) ? nameof(obj) : nullMsg);
            if (obj != null)
            {
                var verifyResults = SixnetValidations.Validate(obj, useCase);
                var errorMessages = verifyResults.GetErrorMessages();
                SixnetThrower.ThrowSixnetExceptionIf(!errorMessages.IsNullOrEmpty(), SixnetJsonSerializer.Serialize(errorMessages));
            }
        }

        #endregion

        #region Multipart Form Data

        /// <summary>
        /// To multipart form data
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="source"></param>
        /// <returns></returns>
        public static MultipartFormDataContent ToMultipartFormData<T>(this T source)
        {
            var formData = new MultipartFormDataContent();
            if (source is IEnumerable sourceList)
            {
                if (sourceList.IsNullOrEmpty())
                {
                    return formData;
                }
                var index = 0;
                foreach (var item in sourceList)
                {
                    if (item == null)
                    {
                        continue;
                    }
                    AddObject(formData, item, $"[{index}]");
                    index++;
                }
            }
            else
            {
                AddObject(formData, source, string.Empty);
            }
            return formData;
        }

        private static void AddObject(MultipartFormDataContent formData, object obj, string prefix)
        {
            var properties = obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var property in properties)
            {
                if (!property.CanRead || property.GetIndexParameters().Length > 0)
                {
                    continue;
                }
                var value = property.GetValue(obj);
                if (value == null)
                {
                    continue;
                }
                var fieldName = string.IsNullOrEmpty(prefix)
                    ? property.Name
                    : prefix + "." + property.Name;

                if (value is byte[] bytes)
                {
                    var content = new ByteArrayContent(bytes);
                    content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    var fileName = obj.GetType().GetProperty("FileName")?.GetValue(obj)?.ToString();
                    formData.Add(content, fieldName, fileName ?? property.Name);
                }
                else if (value is string || IsSimpleType(value.GetType()))
                {
                    formData.Add(new StringContent(Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""), fieldName);
                }
                else if (value is IEnumerable enumerable)
                {
                    var index = 0;
                    foreach (var element in enumerable)
                    {
                        if (element != null)
                        {
                            AddObject(formData, element, $"{fieldName}[{index}]");
                        }
                        index++;
                    }
                }
                else
                {
                    AddObject(formData, value, fieldName);
                }
            }
        }

        private static bool IsSimpleType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type.IsPrimitive
                || type.IsEnum
                || type == typeof(decimal)
                || type == typeof(DateTime)
                || type == typeof(DateTimeOffset)
                || type == typeof(TimeSpan)
                || type == typeof(Guid);
        }

        #endregion
    }
}
