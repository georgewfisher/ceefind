using System;
using System.Runtime.InteropServices;
using CeeFind.Utils;

namespace CeeFind
{
    /// <summary>
    /// The page shown when CeeFind is started on its own, from the Start menu or by
    /// double-clicking it, rather than typed into a terminal.
    ///
    /// Started that way Windows gives it a console of its own, which closes the moment
    /// CeeFind exits, so the usage text it used to print flashed past unread. The Store
    /// lists CeeFind in the Start menu (it rejects apps that hide themselves), so that
    /// launch is often a new user's first contact with it.
    /// </summary>
    internal static class Welcome
    {
        /// <summary>
        /// True when no other process shares this console, which is what being launched
        /// outside a terminal looks like. Typed into PowerShell or cmd, the shell is
        /// attached too.
        /// </summary>
        internal static bool OwnsConsole()
        {
            if (!OperatingSystem.IsWindows() || Console.IsInputRedirected || Console.IsOutputRedirected)
            {
                return false;
            }

            try
            {
                uint[] processes = new uint[2];
                return GetConsoleProcessList(processes, (uint)processes.Length) == 1;
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal static int Run()
        {
            Console.WriteLine();
            ConsoleColours.WriteLine("  CeeFind", ConsoleColor.White);
            Console.WriteLine("  Find files, and things inside them, by looking in likely places first.");
            Console.WriteLine();
            Console.WriteLine("  CeeFind is a command-line tool. Open PowerShell or Command Prompt");
            Console.WriteLine("  and type one of these from any folder:");
            Console.WriteLine();
            ConsoleColours.WriteLine("    f *.cs              find files by name", ConsoleColor.Yellow);
            ConsoleColours.WriteLine("    f *.cs override     find .cs files that contain \"override\"", ConsoleColor.Yellow);
            ConsoleColours.WriteLine("    cx readme.md        open the first match", ConsoleColor.Yellow);
            ConsoleColours.WriteLine("    c *.csproj          go to the folder of the first match", ConsoleColor.Yellow);
            Console.WriteLine();
            Console.WriteLine("  It gets faster the more you use it: CeeFind remembers where it found");
            Console.WriteLine("  things and looks there first next time.");
            Console.WriteLine();
            ConsoleColours.WriteLine("  Setting up c", ConsoleColor.Cyan);
            Console.WriteLine("  c changes your terminal's current folder, which only the shell itself");
            Console.WriteLine("  can do, so it needs a line in your PowerShell profile. For Command");
            Console.WriteLine("  Prompt or bash, run \"ceefind init\" in a terminal instead.");
            Console.WriteLine();
            Console.WriteLine("  More help: f --help        Privacy: nothing leaves this PC");
            Console.WriteLine();
            ConsoleColours.WriteLine("  Press S to set up c for PowerShell, or any other key to close.", ConsoleColor.White);

            if (Console.ReadKey(intercept: true).Key != ConsoleKey.S)
            {
                return 0;
            }

            Console.WriteLine();
            int result = ShellInit.InstallPowerShell();
            Console.WriteLine();
            ConsoleColours.WriteLine("  Press any key to close.", ConsoleColor.White);
            Console.ReadKey(intercept: true);
            return result;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetConsoleProcessList(uint[] processList, uint processCount);
    }
}
