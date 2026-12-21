using System;
using System.Text.Json.Serialization;

namespace CeeFind
{
    internal class SearchSettings
    {
        [JsonIgnore]
        public bool IsVerbose { get; set; }
        public bool IncludeBinary { get; set; }
        public bool SearchInFiles { get; set; }
        [JsonIgnore]
        public bool IsSilent { get; set; }
        [JsonIgnore]
        public bool ShowHistory { get; set; }
        public bool ScanAllFiles { get; set; }
        [JsonIgnore]
        public bool OutputDirectoriesOnly { get; set; }

        /// <summary>
        /// What to do with the first result: print it, print its directory alone for a
        /// shell wrapper to cd into, or open it. Set by --cd and --open, or by invoking
        /// the executable as c or cx.
        /// </summary>
        [JsonIgnore]
        public ResultAction Action { get; set; }
        public bool Up { get; internal set; }
        public bool First { get; set; }
        public bool SearchFilesOnly { get; set; }
        [JsonIgnore]
        public bool WriteStateAsJson { get; set; }
        [JsonIgnore]
        public bool NoRegexAssist { get; set; }
        public bool CaseSensitive { get; set; }
        [JsonIgnore]
        public bool ShowPreviousResults { get; set; }
        [JsonIgnore]
        public bool IgnoreNewLines { get; set; }

        /// <summary>Go through each folder's files most recently modified first.</summary>
        [JsonIgnore]
        public bool NewestFirst { get; set; }
    }
}
