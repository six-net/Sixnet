// "Company © 2025. All rights reserved."

using Microsoft.Extensions.Localization;

namespace Sixnet.Localization
{
    /// <summary>
    /// Sixnet localization options
    /// </summary>
#pragma warning disable CS3009
    public class SixnetLocalizationOptions : LocalizationOptions
#pragma warning restore CS3009
    {
        /// <summary>
        /// Json resource path
        /// </summary>
        public string JsonResourcePath { get; set; } = "Resources";

        /// <summary>
        /// Whether Auto localize exception message
        /// </summary>
        public bool AutoLocalizeExceptionMessage { get; set; } = true;

        /// <summary>
        /// Gets or sets the resource source
        /// </summary>
        public SixnetLocalizationResourceSource ResourceSource { get; set; } = SixnetLocalizationResourceSource.JSON;
    }

    public enum SixnetLocalizationResourceSource
    {
        Resx = 2,
        JSON = 4,
        Database = 8
    }
}
