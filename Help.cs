using System;

namespace CeeFind
{
    /// <summary>
    /// Usage text.
    ///
    /// Worth its own file because it is the first thing a new user sees and the only
    /// documentation most will read. Previously there was none: --help and -? were treated
    /// as search filters and silently found nothing.
    /// </summary>
    internal static class Help
    {
        internal static void Show()
        {
            Console.WriteLine(@"CeeFind - find files, and things inside them, by looking in likely places first.

USAGE
  f <file filter> [more filters...] [not <filter>...] [-- <text to find>...] [flags]
  c <file filter>          go to the directory containing the first match
  cx <file filter>         run the first match

FINDING FILES
  f *.java                 files ending .java
  f .*Aggregation.cs       regular expression against the whole name
  f *.java *.cs --         either type
  f *.java not *test* --   excluding a pattern

FINDING TEXT INSIDE FILES
  f *.java override        .java files containing 'override'
  f *.java override sql    containing both
  f * \r\n -ml             files with CRLF line endings

  File filters are regular expressions, except that a bare '*' is read as '.*' so
  that '*.cpp' works as expected. Use -r to disable that assistance. Text filters
  are always regular expressions.

FLAGS
  -v, --verbose            what is being searched, progress and a summary
  -p, --history            previous searches from this directory
  -f, --first              stop at the first result
  -t, --newest             most recently modified files first, within each folder
  -d, --dirs               print the directories containing matches, once each
  -l, --files              print file names only
  -b, --binary             include binary and files over 1MB
  -s, --sensitive          case sensitive
  -r, --regex              no regular expression assistance
  -m, --multiline          match across line endings
  -u, --up                 search parent directories if nothing is found
  -q, --quiet              print nothing and stop at the first match; see EXIT CODES
      --export-index       write a copy of the index to state.json
  -h, --help               show this

  Letters can be combined: -tl is -t -l.

ACTING ON A RESULT
      --cd                 print the directory of the first match, alone
      --open               open the first match with its associated program

EXIT CODES
  0    something was found
  1    nothing matched
  2    the command could not be understood
  130  stopped with Ctrl+C; press it twice to stop at once

SHELL INTEGRATION
  c changes the directory of the shell you are in, which only the shell can do.
  --cd prints the target and nothing else so a one-line function can wrap it:

      function c { Set-Location (ceefind --cd $args) }      # PowerShell
      c() { cd ""$(ceefind --cd ""$@"")""; }                    # bash or zsh

  Run 'ceefind init' for the full setup. Installed from the Store, f and cx work
  immediately with no setup, but c still needs 'ceefind init' - it can only print
  the path when run as a bare command, the same as --cd above.

CeeFind remembers where it found things and looks there first next time. The index
lives in %LOCALAPPDATA%\CeeFind (inside CeeFind's own app data folder when
installed from the Store) and can be deleted at any time.");
        }
    }
}
