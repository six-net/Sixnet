// "Company © 2025. All rights reserved."

using System.Data;

using Sixnet.Logging;

namespace Sixnet.Development.Data.Database
{
    /// <summary>
    /// Database execution statement
    /// </summary>
    public class SixnetExecutionDatabaseStatement : SixnetDatabaseStatement
    {
        private SixnetExecutionDatabaseStatement()
        {

        }

        /// <summary>
        /// Indicates whether must arrect data
        /// </summary>
        public bool MustAffectData { get; set; }

        /// <summary>
        /// Indicates whether has pre script
        /// </summary>
        public bool HasPreScript { get; set; }

        /// <summary>
        /// Incr script
        /// </summary>
        public string IncrScript { get; set; }

        /// <summary>
        /// Indicates whether perform alone
        /// </summary>
        public bool PerformAlone
        {
            get
            {
                return HasPreScript || ScriptType != CommandType.Text || MustAffectData || !string.IsNullOrWhiteSpace(IncrScript);
            }
        }

        public static SixnetExecutionDatabaseStatement Create(SixnetDatabaseType databaseType, Action<SixnetExecutionDatabaseStatement> configure)
        {
            var data = new SixnetExecutionDatabaseStatement();
            configure?.Invoke(data);

            SixnetFrameworkLogManager.LogDatabaseExecutionStatement(data.GetType(), databaseType, data);

            return data;
        }

        internal static SixnetExecutionDatabaseStatement CreateGroup(Action<SixnetExecutionDatabaseStatement> configure)
        {
            var data = new SixnetExecutionDatabaseStatement();
            configure?.Invoke(data);
            return data;
        }
    }
}
