using System;
using System.Collections.Generic;
using System.Linq;

namespace CeeFind
{
    /// <summary>
    /// A filter as the user typed it, and the regular expression it is searched as.
    /// </summary>
    internal sealed record SearchFilter(string Typed, string Pattern);

    /// <summary>
    /// The result of reading a command line: either something to do, or a reason not to.
    /// </summary>
    internal sealed class ParsedCommand
    {
        internal SearchSettings Settings { get; init; }

        internal List<SearchFilter> FilenameFilters { get; init; } = new List<SearchFilter>();

        internal List<SearchFilter> NegativeFilenameFilters { get; init; } = new List<SearchFilter>();

        internal List<SearchFilter> InFileFilters { get; init; } = new List<SearchFilter>();

        /// <summary>
        /// Set when a path was given as part of a filter, as in C:\code\*.txt.
        /// </summary>
        internal string RootOverride { get; init; }

        /// <summary>
        /// Set when the command line asks for something other than a search - help, shell
        /// integration, or a malformed option. Nothing else should happen when this has a
        /// value, and in particular the index should not be opened.
        /// </summary>
        internal int? ExitCode { get; init; }
    }

    /// <summary>
    /// Reads a command line.
    ///
    /// Kept apart from running a search for one reason above tidiness: the index used to
    /// be opened before the arguments were read, so asking for --help or shell
    /// integration, or mistyping an option, created a database on disk. Deciding what was
    /// asked for has no business touching anything.
    /// </summary>
    internal static class CommandLine
    {
        internal static ParsedCommand Parse(string[] args, int exitFound, int exitUsageError)
        {
            if (args.Length == 0 && Welcome.OwnsConsole())
            {
                return new ParsedCommand { ExitCode = Welcome.Run() };
            }

            if (args.Length == 0 || args.Any(IsHelpRequest))
            {
                Help.Show();
                return new ParsedCommand { ExitCode = args.Length == 0 ? exitUsageError : exitFound };
            }

            if (string.Equals(args[0], "init", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length < 2)
                {
                    ShellInit.ShowInstructions();
                    return new ParsedCommand { ExitCode = exitFound };
                }

                if (args.Length == 3 && string.Equals(args[2], "--install", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(args[1], "powershell", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(args[1], "pwsh", StringComparison.OrdinalIgnoreCase))
                    {
                        return new ParsedCommand { ExitCode = ShellInit.InstallPowerShell() };
                    }

                    Console.Error.WriteLine($"ceefind: --install is only available for PowerShell; run 'ceefind init' for {args[1]}");
                    return new ParsedCommand { ExitCode = exitUsageError };
                }

                return new ParsedCommand { ExitCode = ShellInit.Emit(args[1]) };
            }

            SearchSettings settings = new SearchSettings();

            // MSIX registers 'cx' as an alias, so the same binary may be launched under
            // that name without a shell profile; --cd and --open can still override it.
            ApplyAction(settings, ResultActions.FromInvocationName());

            // Options are read before any filter, because -r changes how filters are
            // converted and may be typed after them.
            foreach (string arg in args.Where(a => a.StartsWith('-') && a != "--"))
            {
                if (!TryReadOption(arg, out string option)
                    || !(Apply(settings, option) || ApplyCombined(settings, arg)))
                {
                    Console.Error.WriteLine($"ceefind: unknown option '{arg}'");
                    Console.Error.WriteLine("Run 'f --help' to see the available options.");
                    return new ParsedCommand { ExitCode = exitUsageError };
                }
            }

            if (settings.Quiet)
            {
                // Only the exit code matters, and one match decides it.
                settings.First = true;
                settings.IsVerbose = false;
            }

            List<SearchFilter> filters = new List<SearchFilter>();
            List<SearchFilter> negativeFilters = new List<SearchFilter>();
            List<SearchFilter> inFileFilters = new List<SearchFilter>();
            string rootOverride = null;

            bool containsDivider = args.Any(a => a == "--");
            bool filenamePart = true;
            bool isNegated = false;

            foreach (string arg in args)
            {
                if (arg == "--")
                {
                    filenamePart = false;
                    continue;
                }

                if (arg.StartsWith('-'))
                {
                    continue;
                }

                if (filenamePart && arg == "not")
                {
                    isNegated = true;
                    continue;
                }

                if (filenamePart)
                {
                    string filter = arg;
                    if (DiscoverRootPath(arg, out string replacementRoot, out string filterWithoutRoot))
                    {
                        filter = filterWithoutRoot;
                        rootOverride = replacementRoot;
                    }

                    if (isNegated)
                    {
                        negativeFilters.Add(new SearchFilter(filter, CleanFilenameFilter(filter, settings)));
                    }
                    else if (arg != "*")
                    {
                        filters.Add(new SearchFilter(filter, CleanFilenameFilter(filter, settings)));
                    }

                    if (!containsDivider)
                    {
                        filenamePart = false;
                    }

                    continue;
                }

                inFileFilters.Add(new SearchFilter(arg, CleanInFileFilter(arg, settings)));
            }

            settings.SearchInFiles = inFileFilters.Count > 0;

            return new ParsedCommand
            {
                Settings = settings,
                FilenameFilters = filters,
                NegativeFilenameFilters = negativeFilters,
                InFileFilters = inFileFilters,
                RootOverride = rootOverride,
            };
        }

        private static void ApplyAction(SearchSettings settings, ResultAction action)
        {
            settings.Action = action;

            if (action == ResultAction.ChangeDirectory)
            {
                // Both implied: a wrapper can only cd to one directory.
                settings.First = true;
                settings.OutputDirectoriesOnly = true;
            }
            else if (action == ResultAction.Open)
            {
                settings.First = true;
            }
        }

        /// <summary>
        /// Applies one option, or reports that it is not recognised.
        /// </summary>
        private static bool Apply(SearchSettings settings, string option)
        {
            switch (option)
            {
                case "quiet":
                case "q": settings.Quiet = true; return true;

                case "binary":
                case "b": settings.IncludeBinary = true; return true;

                case "verbose":
                case "v": settings.IsVerbose = true; return true;

                case "history":
                case "p": settings.ShowHistory = true; return true;

                case "dirs":
                case "dir":
                case "d": settings.OutputDirectoriesOnly = true; return true;

                case "files":
                case "file":
                case "l": settings.SearchFilesOnly = true; return true;

                case "up":
                case "u": settings.Up = true; return true;

                case "first":
                case "f": settings.First = true; return true;

                case "cd": ApplyAction(settings, ResultAction.ChangeDirectory); return true;
                case "open": ApplyAction(settings, ResultAction.Open); return true;

                case "newest":
                case "t": settings.NewestFirst = true; return true;

                case "sensitive":
                case "s": settings.CaseSensitive = true; return true;

                case "export-index": settings.WriteStateAsJson = true; return true;

                case "regex":
                case "r": settings.NoRegexAssist = true; return true;

                case "multiline":
                case "m": settings.Multiline = true; return true;

                default: return false;
            }
        }

        /// <summary>
        /// Applies letters run together after one dash, so -tl is -t -l. Tried only once
        /// the whole word has not matched: -files has always been accepted with one dash.
        /// </summary>
        private static bool ApplyCombined(SearchSettings settings, string arg)
        {
            return !arg.StartsWith("--")
                && arg.Length > 2
                && arg.Substring(1).ToLowerInvariant().All(letter => Apply(settings, letter.ToString()));
        }

        /// <summary>
        /// Reads an option, enforcing the usual shape: a single dash introduces one
        /// letter, two dashes introduce a name.
        ///
        /// A long name after one dash is also allowed, because CeeFind has always
        /// accepted -verbose and breaking that would be gratuitous. What is not allowed is
        /// anything malformed - three dashes, or a run of letters after a single dash -
        /// which was previously trimmed until it matched something, so '---v' quietly
        /// behaved as '-v'.
        /// </summary>
        private static bool TryReadOption(string arg, out string name)
        {
            name = null;

            if (arg.StartsWith("--"))
            {
                if (arg.Length < 4 || arg[2] == '-')
                {
                    return false;
                }

                name = arg.Substring(2).ToLowerInvariant();
                return true;
            }

            if (arg.Length < 2 || arg[1] == '-')
            {
                return false;
            }

            name = arg.Substring(1).ToLowerInvariant();
            return true;
        }

        private static bool IsHelpRequest(string arg)
        {
            switch (arg.ToLowerInvariant())
            {
                case "-h":
                case "-help":
                case "--help":
                case "-?":
                case "/?":
                case "help":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Allows a root path to be given as part of a filter, as in C:\code\*.txt.
        /// </summary>
        private static bool DiscoverRootPath(string filter, out string rootDirectoryString, out string replacementFilter)
        {
            rootDirectoryString = string.Empty;
            replacementFilter = filter;

            int lastSeparator = filter.LastIndexOfAny(new[] { '\\', '/' });
            if (lastSeparator < 0)
            {
                return false;
            }

            rootDirectoryString = filter.Substring(0, lastSeparator);
            replacementFilter = filter.Substring(lastSeparator + 1);
            return rootDirectoryString.Length > 0;
        }

        private static string CleanFilenameFilter(string arg, SearchSettings settings)
        {
            string filter = arg;

            if (settings.NoRegexAssist)
            {
                return filter;
            }

            if (!filter.StartsWith("^"))
            {
                filter = string.Concat("^", filter);
            }

            if (!filter.EndsWith("$"))
            {
                filter = string.Concat(filter, "$");
            }

            if (System.Text.RegularExpressions.Regex.IsMatch(filter, "(?<!\\.)\\*"))
            {
                filter = System.Text.RegularExpressions.Regex.Replace(filter, "(?<!\\.)\\*", ".*");
            }

            return Utils.FilterAnalysis.EscapeLiteralDots(filter);
        }

        private static string CleanInFileFilter(string arg, SearchSettings settings)
        {
            if (settings.NoRegexAssist || !System.Text.RegularExpressions.Regex.IsMatch(arg, "(?<!\\.)\\*\\."))
            {
                return arg;
            }

            return System.Text.RegularExpressions.Regex.Replace(arg, "(?<!\\.)\\*\\.", "\\..*");
        }
    }
}
