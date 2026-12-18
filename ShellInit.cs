using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace CeeFind
{
    /// <summary>
    /// Emits the shell integration for c, f and cx.
    ///
    /// c has to change the directory of the shell that invoked it, and no child process
    /// can do that - it can only change its own. So c cannot be an executable, however it
    /// is installed; it has to be a function inside the shell itself.
    ///
    /// Printing that function rather than shipping script files is what lets CeeFind be
    /// installed by any means. Script files have to sit on PATH to be found, which rules
    /// out packaged installs: an MSIX execution alias can only register a real .exe. A
    /// function the user adds to their own profile works the same way whether CeeFind
    /// arrived from the Store, from a package manager, or from a folder.
    ///
    /// The generated code calls ceefind by name rather than by path, so an upgrade that
    /// moves the executable does not leave a profile pointing at the old one.
    /// </summary>
    internal static class ShellInit
    {
        internal static int Emit(string shell)
        {
            switch ((shell ?? string.Empty).ToLowerInvariant())
            {
                case "powershell":
                case "pwsh":
                    Console.WriteLine(PowerShell);
                    return 0;

                case "cmd":
                    Console.WriteLine(Cmd);
                    return 0;

                case "bash":
                case "zsh":
                    Console.WriteLine(Posix);
                    return 0;

                default:
                    Console.Error.WriteLine($"ceefind: unknown shell '{shell}'");
                    Console.Error.WriteLine("Supported: powershell, cmd, bash, zsh");
                    return 2;
            }
        }

        /// <summary>
        /// What --install adds to the profile. A bare "ceefind init powershell | iex"
        /// turned any failure into an error block at every shell start - an old build
        /// earlier on PATH did exactly that. This warns once per shell instead, and does
        /// nothing at all if CeeFind is no longer installed.
        /// </summary>
        private static readonly string[] PowerShellProfileBlock =
        {
            "if (Get-Command ceefind -CommandType Application -ErrorAction SilentlyContinue) {",
            "    if ($ceefindInit = (ceefind init powershell 2>$null) -join \"`n\") { Invoke-Expression $ceefindInit }",
            "    else { Write-Warning \"CeeFind: 'ceefind init powershell' failed, so f, c and cx are not set up. Run it to see why.\" }",
            "}",
        };

        /// <summary>
        /// Adds the PowerShell integration to the user's profile, for the welcome page and
        /// for "ceefind init powershell --install".
        ///
        /// Pasting a line into $PROFILE, which is what the instructions used to say, fails
        /// on a fresh machine because the profile folder does not exist yet, and on Windows
        /// PowerShell can appear to succeed while doing nothing, because its default
        /// execution policy refuses to run profiles. This creates the folder, and reports
        /// the policy rather than changing it: that is a security setting, the user's to
        /// make.
        ///
        /// It writes the all-hosts profile (profile.ps1) so that c also works in the VS
        /// Code and ISE terminals, which do not read the console host's profile.
        /// </summary>
        internal static int InstallPowerShell()
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(documents))
            {
                Console.Error.WriteLine("ceefind: could not find your Documents folder, where PowerShell keeps its profile");
                return 2;
            }

            List<string> profileFolders = new List<string> { Path.Combine(documents, "WindowsPowerShell") };
            string pwshFolder = Path.Combine(documents, "PowerShell");
            if (Directory.Exists(pwshFolder) || IsOnPath("pwsh.exe"))
            {
                profileFolders.Add(pwshFolder);
            }

            bool failed = false;
            foreach (string folder in profileFolders)
            {
                string profile = Path.Combine(folder, "profile.ps1");
                try
                {
                    if (AlreadyInstalled(folder))
                    {
                        Console.WriteLine($"  Already set up: {profile}");
                        continue;
                    }

                    AppendToProfile(profile);
                    Console.WriteLine($"  Added to {profile}");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Console.Error.WriteLine($"  Could not write {profile} - {ex.Message}");
                    failed = true;
                }
            }

            string policy = WindowsPowerShellExecutionPolicy();
            if (string.Equals(policy, "Restricted", StringComparison.OrdinalIgnoreCase)
                || string.Equals(policy, "AllSigned", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine();
                Console.WriteLine($"  Windows PowerShell will not run profiles under its current setting ({policy}).");
                Console.WriteLine("  To allow scripts you write yourself, run this once in PowerShell:");
                Console.WriteLine();
                Console.WriteLine("      Set-ExecutionPolicy RemoteSigned -Scope CurrentUser");
                Console.WriteLine();
                Console.WriteLine("  PowerShell 7 (pwsh) allows them already.");
            }

            Console.WriteLine();
            Console.WriteLine("  Open a new PowerShell window, then try:  c *.csproj");
            return failed ? 2 : 0;
        }

        /// <summary>
        /// Checks the all-hosts profile and the console host's own, since the instructions
        /// used to say to put the line in the latter. Running it twice would not break
        /// anything, but it would cost a second ceefind launch every time a shell starts.
        /// </summary>
        private static bool AlreadyInstalled(string profileFolder)
        {
            foreach (string name in new[] { "profile.ps1", "Microsoft.PowerShell_profile.ps1" })
            {
                string path = Path.Combine(profileFolder, name);
                if (File.Exists(path)
                    && File.ReadAllText(path).Contains("ceefind init powershell", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Appends in the file's existing encoding. Windows PowerShell writes UTF-16 with
        /// "Out-File" and ">", and UTF-8 bytes appended to a UTF-16 file corrupt it.
        /// </summary>
        private static void AppendToProfile(string profile)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(profile));

            Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            bool needsNewline = false;
            if (File.Exists(profile))
            {
                byte[] start = new byte[2];
                using (FileStream stream = File.OpenRead(profile))
                {
                    if (stream.Read(start, 0, 2) == 2)
                    {
                        if (start[0] == 0xFF && start[1] == 0xFE)
                        {
                            encoding = Encoding.Unicode;
                        }
                        else if (start[0] == 0xFE && start[1] == 0xFF)
                        {
                            encoding = Encoding.BigEndianUnicode;
                        }
                    }
                }

                string existing = File.ReadAllText(profile);
                needsNewline = existing.Length > 0 && !existing.EndsWith('\n');
            }

            // Appending to a file that has content never writes a second byte order mark.
            using StreamWriter writer = new StreamWriter(profile, append: true, encoding);
            if (needsNewline)
            {
                writer.WriteLine();
            }

            writer.WriteLine("# Added by CeeFind: defines f, c and cx. See \"ceefind init\".");
            foreach (string line in PowerShellProfileBlock)
            {
                writer.WriteLine(line);
            }
        }

        private static bool IsOnPath(string executable)
        {
            foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
            {
                if (!string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder.Trim(), executable)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The effective policy, as Windows PowerShell itself reports it, or null if it
        /// could not be asked. Reading the registry instead would miss Group Policy.
        ///
        /// PSModulePath is cleared for the child: run from PowerShell 7, ceefind inherits
        /// its module path, and Windows PowerShell then fails to load Get-ExecutionPolicy.
        /// Its error output is captured either way, so a failure here stays silent.
        /// </summary>
        private static string WindowsPowerShellExecutionPolicy()
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command Get-ExecutionPolicy")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                start.Environment.Remove("PSModulePath");

                using Process process = Process.Start(start);
                process.ErrorDataReceived += (_, _) => { };
                process.BeginErrorReadLine();
                string output = process.StandardOutput.ReadToEnd().Trim();
                return process.WaitForExit(10000) && process.ExitCode == 0 ? output : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        internal static void ShowInstructions()
        {
            Console.WriteLine(@"CeeFind shell integration

  c changes the directory of the shell you are in. Only the shell itself can do
  that, so c has to be a shell function rather than a program.

  Add the line for your shell to your profile, then open a new terminal.

POWERSHELL
  Run once:

      ceefind init powershell --install

  That adds a few lines to profile.ps1, creating it if needed, which run
  'ceefind init powershell' each time PowerShell starts. To do it by hand:

      ceefind init powershell | Out-String | Invoke-Expression

CMD
  Save the output somewhere and run it from your AutoRun:

      ceefind init cmd > ""%USERPROFILE%\ceefind.cmd""
      reg add ""HKCU\Software\Microsoft\Command Processor"" /v AutoRun ^
          /t REG_EXPAND_SZ /d ""%USERPROFILE%\ceefind.cmd"" /f

BASH OR ZSH
  Add to ~/.bashrc or ~/.zshrc:

      eval ""$(ceefind init bash)""

  Afterwards:
      f <pattern>     find files
      c <pattern>     go to the directory of the first match
      cx <pattern>    run the first match");
        }

        private const string PowerShell = @"function f { ceefind @args }

function c {
    $target = ceefind --cd @args
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($target)) {
        Write-Host ""Could not find $args"" -ForegroundColor Yellow
        return
    }
    Set-Location -LiteralPath $target
}

function cx { ceefind --open @args }";

        private const string Cmd = @"@echo off
rem Doskey macros expand at the interactive prompt, where a for variable takes a
rem single percent sign. This file is read as a batch script first, which consumes
rem one of each pair, so they are written doubled here to arrive singled.
doskey f=ceefind $*
doskey c=for /f ""delims="" %%i in ('ceefind --cd $*') do @cd /d ""%%i""
doskey cx=ceefind --open $*";

        private const string Posix = @"f() { ceefind ""$@""; }

c() {
    local target
    target=$(ceefind --cd ""$@"") || { echo ""Could not find $*"" >&2; return 1; }
    [ -n ""$target"" ] || { echo ""Could not find $*"" >&2; return 1; }
    cd ""$target""
}

cx() { ceefind --open ""$@""; }";
    }
}
