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
        /// <summary>Print nothing and stop at the first match: only the exit code is wanted.</summary>
        [JsonIgnore]
        public bool Quiet { get; set; }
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
        /// <summary>Read each file as one string, so a pattern can span lines.</summary>
        [JsonIgnore]
        public bool Multiline { get; set; }

        /// <summary>Go through each folder's files most recently modified first.</summary>
        [JsonIgnore]
        public bool NewestFirst { get; set; }
    }
}
