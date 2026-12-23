using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CeeFind.Utils;

namespace CeeFind
{
    /// <summary>
    /// What -v prints before the search starts: where it is looking, what for, and which
    /// flags are on or off, named as they would be typed.
    /// </summary>
    internal static class VerboseHeader
    {
        private const int LabelWidth = 11;

        internal static void Show(DirectoryInfo root, ParsedCommand command)
        {
            Console.WriteLine($"Searching {root.FullName}");

            if (command.FilenameFilters.Count == 0)
            {
                Console.WriteLine(Label("Files") + "everything");
            }

            ShowFilters("Files", "  or", command.FilenameFilters);
            ShowFilters("Not", "  or", command.NegativeFilenameFilters);
            ShowFilters("Text", " and", command.InFileFilters);

            List<(string Name, bool On)> flags = Flags(command.Settings);
            ShowFlags("On", flags.Where(f => f.On).Select(f => f.Name), ConsoleColor.Green);
            ShowFlags("Off", flags.Where(f => !f.On).Select(f => f.Name), ConsoleColor.DarkGray);
            Console.WriteLine();
        }

        /// <summary>
        /// Only flags that change a search. --cd and --open also turn on -f and -d, so they
        /// appear when used, but listing them as "off" would suggest typing them.
        /// --export-index is a one-off, so it is treated the same way.
        /// </summary>
        private static List<(string Name, bool On)> Flags(SearchSettings settings)
        {
            List<(string Name, bool On)> flags = new List<(string Name, bool On)>
            {
                ("-v verbose", settings.IsVerbose),
                ("-t newest first", settings.NewestFirst),
                ("-f first result only", settings.First),
                ("-l file names only", settings.SearchFilesOnly),
                ("-d folders only", settings.OutputDirectoriesOnly),
                ("-s case sensitive", settings.CaseSensitive),
                ("-r exact regex", settings.NoRegexAssist),
                ("-m match across lines", settings.Multiline),
                ("-b binary and large files", settings.IncludeBinary),
                ("-u try parent folders", settings.Up),
                ("-q exit code only", settings.Quiet),
            };

            if (settings.WriteStateAsJson)
            {
                flags.Add(("--export-index", true));
            }

            if (settings.Action == ResultAction.ChangeDirectory)
            {
                flags.Add(("--cd", true));
            }
            else if (settings.Action == ResultAction.Open)
            {
                flags.Add(("--open", true));
            }

            return flags;
        }

        /// <summary>
        /// Shows each filter as typed, with the regular expression it became alongside
        /// when the two differ.
        /// </summary>
        private static void ShowFilters(string label, string joiner, List<SearchFilter> filters)
        {
            if (filters.Count == 0)
            {
                return;
            }

            int width = filters.Max(f => f.Typed.Length);
            for (int i = 0; i < filters.Count; i++)
            {
                string typed = filters[i].Typed;
                string lead = Label(i == 0 ? label : joiner);

                if (typed == filters[i].Pattern)
                {
                    Console.WriteLine(lead + typed);
                }
                else
                {
                    Console.Write(lead + typed.PadRight(width) + "  ");
                    ConsoleColours.WriteLine($"as {filters[i].Pattern}", ConsoleColor.DarkGray);
                }
            }
        }

        private static void ShowFlags(string label, IEnumerable<string> names, ConsoleColor colour)
        {
            string line = Label(label);
            bool lineIsEmpty = true;
            foreach (string name in names)
            {
                if (!lineIsEmpty && line.Length + 3 + name.Length >= ConsoleLayout.WrapWidth)
                {
                    ConsoleColours.WriteLine(line, colour);
                    line = Label(string.Empty);
                    lineIsEmpty = true;
                }

                line += (lineIsEmpty ? string.Empty : "   ") + name;
                lineIsEmpty = false;
            }

            ConsoleColours.WriteLine(line, colour);
        }

        private static string Label(string label) => ("  " + label).PadRight(LabelWidth);
    }
}
