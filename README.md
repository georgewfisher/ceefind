# CeeFind - smart, all in one find tool with simple index

Principles:
1. Look in familiar places. *If you lost something before, it's likely to be where you found it last time*
2. Look in similar places. *If you lost something in another house, it's likely to be in a similar place in that house*
3. If a place looks similar, maybe it is. *If you lost something in a building that looks like a house, act as if it were a house*
4. Don't remember everything.

Usable:
* Simple shortcuts `f` and `c`:
	* f is search
	* c is GO TO
* Actually useful verbose mode so you know what's going on:
	* Time estimates
	* Progress information / summary statistics
* Works in Cmdshell and Powershell

Smart:
* Searches nearby previous results before searching everywhere
* Matches similar directory patterns across multiple root paths
* Minimally indexes in a single file for quick scans

## Installation

Install from the Microsoft Store, which registers `f` and `cx` for you with no
setup. `c` needs one step (see Shell integration below); opening CeeFind from the
Start menu offers to do it for PowerShell.

To build from source instead, using the .NET SDK (https://dotnet.microsoft.com/en-us/download):

1. `.\build.ps1` builds Release for x64.

	`.\build.ps1 -Publish` produces a standalone executable with no .NET runtime
	dependency, in `.\publish`. Add `-Runtime win-arm64` for Arm64 devices.

2. Add the output directory to your `PATH` environment variable.

3. Set up the shell integration (see below).

## Shell integration

`c` changes the directory of the shell you are in. No program can do that — a
process can only change its own directory — so `c` has to be a function inside
the shell itself.

`--cd` exists to make that function trivial: it prints the directory of the first
match and nothing else, so a one-liner is enough.

```powershell
function c { Set-Location (ceefind --cd $args) }   # PowerShell
```
```bash
c() { cd "$(ceefind --cd "$@")"; }                 # bash or zsh
```

`--open` needs no wrapper at all, since launching a file is something a program
can do itself.

Run `ceefind init` for the full setup, or set up your shell directly:

**PowerShell** — run once:

```powershell
ceefind init powershell --install
```

That adds a short block to your profile (`profile.ps1`, for Windows PowerShell
and, if installed, PowerShell 7), creating it if needed, which runs
`ceefind init powershell` each time PowerShell starts. If `ceefind` fails it shows
a one-line warning rather than an error, and if CeeFind is uninstalled it does
nothing. Windows PowerShell's default execution policy blocks profiles; if yours
does, the command says so and how to allow them.

To set it up by hand instead, add this to your profile:

```powershell
ceefind init powershell | Out-String | Invoke-Expression
```

**Bash or Zsh** — add to `~/.bashrc` or `~/.zshrc`:

```bash
eval "$(ceefind init bash)"
```

**Cmd** — save the macros and load them from AutoRun:

```bat
ceefind init cmd > "%USERPROFILE%\ceefind.cmd"
reg add "HKCU\Software\Microsoft\Command Processor" /v AutoRun ^
    /t REG_EXPAND_SZ /d "%USERPROFILE%\ceefind.cmd" /f
```

Installed from the Store, `f` and `cx` are registered as aliases and work with no
setup: the executable reads the name it was invoked under and acts accordingly.
`c` is not an alias, since no program can change its caller's directory; it
needs the shell function above.

## Stored data

CeeFind keeps its index and search history in a SQLite database in a per-user directory:

* Windows: `%LOCALAPPDATA%\CeeFind\index.db`
* Windows, installed from the Store: the same path as the app sees it, but Windows
  creates it inside CeeFind's own app data folder,
  `%LOCALAPPDATA%\Packages\36541BlackWhiteL1.Ceefind_emq23rh744kx2\LocalCache\Local\CeeFind`,
  and removes it on uninstall. If `%LOCALAPPDATA%\CeeFind` already exists from an
  unpackaged install, the Store version uses that instead.
* Other platforms: `$XDG_DATA_HOME`/`~/.local/share` equivalent resolved by .NET

Nothing is written next to the executable, so CeeFind works when installed to a
read-only location such as `Program Files`.

The index loads progressively: directory knowledge is read by name as the search
meets it, and only what a search actually changed is written back, in a single
transaction. Startup cost is therefore flat as the index grows, and concurrent
`f` invocations in different terminals no longer overwrite each other.

To reset the index, delete the database.

### What CeeFind remembers, and what it forgets

Index space is spent in proportion to how hard something is to rediscover:

1. **Directory shape** — which directories, in which recurring layouts, tend to hold
   what you want. This is the primary asset, and the last thing discarded.
2. **Content evidence** — what was found *inside* files. The most expensive knowledge
   to rebuild, because the alternative is re-reading every candidate file.
3. **Specific filenames** — worth remembering, but cheap to find again by walking.
4. **Traversal residue** — directory names that never produced a result. Rebuilt for
   free by the next walk, so evicted first.

Files matched purely by suffix (`*.cs`) are deliberately **not** indexed. One walk
finds them with no file reads, so storing them would consume the budget that the
first two tiers need.

The index is capped at 256MB. Within every tier the measure is how often an entry has
actually been useful — never how old it is. A location you found something in two
years ago is precisely what you are least likely to remember unaided, so age ranks
results but never decides what to discard. Entries are also retired when provably
invalid, noticed for free during a search that was already resolving them.

## Usage

### Examples

#### Find files:

**f [file filter...]**

`f *.java`

`f .*Aggregation.cs`

`f [a-z]+[0-9].cs`

*Note:* the file filter is a regular expression, but `*.` when not in the form to `.*.` is converted to `.*` to allow for filters like `*.cpp`. Then, anchors are added at each end to make the regular expression `^.*\.cpp$`. To disable this assistance use the flag `-r` or `-regex`.

#### Find in files:

**f [file filter] [inside file filter] ...**

`f *.java override`

`f *.java override sql color`

Find filenames with crlf line endings:
`f * \r\n -ml`

Find in file filter is always a regular expression.

#### Find in multiple types of file filters

**f [file filter]... not [negative file filter]... -- [inside file filter]...**

`f *.java *.cs --`

`f *.java *.cs -- override`

`f *.java *.cs not *test* -- override`

#### Go to file:

**c [args]**

`c *.csproj`

`c *.csproj nuget`

### Verbose Flag

It's highly recommended you use the -verbose or -v flag as it provides detailed output of search progress which is invaluable if you have very large count of files.

This includes:
* Where it is searching, and the regular expression each filter became
* Which flags are on, and which others you could use
* File read count
* Progress %, ETA (when statistics are available)
* Summary of requested search
* Top file types skipped (binary and suspected binary)
* Top file extensions scanned

### Flags

|Flag|Description|
|-|-|
|`-b`, `--binary`|Include binary files, and files over 1MB|
|`-v`, `--verbose`|Show progress and other diagnostic information|
|`-p`, `--history`|Show previous searches executed from the current directory|
|`-d`, `--dirs`|Show only the directories containing results, once each|
|`-f`, `--first`|Output only the first result|
|`-t`, `--newest`|Go through each folder's files most recently modified first. Folders keep their usual order, so `cx -t *.log` opens the newest log in the first folder that has one|
|`-l`, `--files`|Show only filenames, not directories or file lines|
|`-s`, `--sensitive`|Case sensitive|
|`-r`, `--regex`|Use pure regular expressions, no conversion|
|`-m`, `--multiline`|Match across line endings, by reading each file whole|
|`-u`, `--up`|Search parent directories if nothing is found|
|`-q`, `--quiet`|Print nothing and stop at the first match, leaving the exit code to say whether anything was found|
|`--export-index`|Write a copy of the index to `state.json`|
|`-h`, `--help`|Show usage|

Single letters take one dash, names take two. A name after one dash — `-verbose` —
is also accepted, since earlier versions only supported that form. Letters can be
combined, so `-tl` is `-t -l`.

### Acting on a result

|Flag|Description|
|-|-|
|`--cd`|Print the directory of the first match, alone, for a shell function to `cd` into|
|`--open`|Open the first match with its associated program|

### Exit codes

|Code|Meaning|
|-|-|
|0|Something was found|
|1|Nothing matched|
|2|The command could not be understood|
|130|Stopped with Ctrl+C. It finishes tidying up for at most 2 seconds; press it again to stop at once|

These follow the convention used by `grep` and `find`, so CeeFind can be used in a
script:

```
f *.config connectionString -q && echo "found one"
```

## Privacy

CeeFind sends nothing anywhere. Everything it learns stays in a local index you
can delete at any time. See [PRIVACY.md](PRIVACY.md).

## Licence

MIT. See [LICENSE](LICENSE).