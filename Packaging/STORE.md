# Store submission

What is ready, what only you can do, and where review is likely to push back.

## Identity

The three values Partner Center issues under **Product Identity** are filled in
in `Package.appxmanifest`:

| Manifest | Partner Center |
|---|---|
| `Identity/@Name` | `36541BlackWhiteL1.Ceefind` |
| `Identity/@Publisher` | `CN=88B73C94-12D4-4F05-BEDE-2F7F384506F4` |
| `Properties/PublisherDisplayName` | `Black & White L1` |

If the app is ever re-created under a new reservation, these come from the
Product Identity page again and need updating to match.

## Building the package

```powershell
# One publish per architecture; both go in the same bundle.
.\build.ps1 -Publish -Runtime win-x64   -OutputDir publish\x64
.\build.ps1 -Publish -Runtime win-arm64 -OutputDir publish\arm64
```

Then package each with `makeappx.exe` from the Windows SDK, pointing at
`Packaging\Package.appxmanifest` with `Assets\` alongside the binaries, and
combine them into a `.msixbundle`.

Store submissions are signed by Microsoft, so no certificate of your own is
needed. Sideloading for testing does need one.

## Testing before submitting

The thing worth proving is the aliases, because they are the reason for
packaging this rather than shipping a zip. After installing the package, in a
**new** terminal:

```
f --help          shows usage
f *.csproj        finds files
cx readme.md      opens the file
```

`c` is not registered as an alias — only `f` and `cx` are, since both do their
whole job as a bare child process. `c` cannot: changing the caller's directory
is impossible for anything launched as a separate process, so there is nothing
useful a bare `c` alias could do beyond printing a path, which looks like it
did nothing. Testing `c` therefore means testing the shell function instead:
run `ceefind init powershell | Out-String | Invoke-Expression` (or the
`cmd`/`bash` equivalent) in that new terminal, then confirm `c *.csproj` moves
you there.

Installing for a test does not need a certificate. With Developer Mode on
(Settings → System → For developers), register the unpacked staging folder:

```powershell
Add-AppxPackage -Register <staging folder>\AppxManifest.xml
# ... test ...
Get-AppxPackage *Ceefind* | Remove-AppxPackage
```

That runs with full package identity: the aliases work, and AppData redirection
applies, which a plain run of `ceefind.exe` would not show.

## Where review pushed back

**`broadFileSystemAccess` was denied, and is not needed.** The first submission
declared it, assuming a packaged app could not otherwise read the folders it
searches. Certification denied it under policy 10.6.3 and suggested removing it.
A build registered as above with only `runFullTrust` then searched
`C:\repos\ceefind`, `C:\Windows\System32\drivers\etc` and OneDrive Documents and
Desktop without error: a full-trust process reads whatever the user's account
can. `broadFileSystemAccess` is for sandboxed apps. Do not add it back.

**No visible window.** The first submission hid CeeFind from the Start menu with
`AppListEntry="none"`, and validation rejected both packages outright: a
"headless app" needs the `HeadlessAppBypass` waiver, which has to be granted by
Microsoft and this account does not have. The entry is now listed. Launched from
Start it shows a welcome page that waits for a key (before 1.0.2.0 it printed
usage into a console that closed at once) and offers to set up `c` for
PowerShell; day to day it is still reached by typing its name.

**Device families.** The package targets `Windows.Desktop` only. In the
submission's package page, leave only Windows 10/11 desktop ticked: a ticked
family with no package for it ("Xbox requires a neutral or x64 package") blocks
the submission.

**Restricted capabilities.** `runFullTrust` is flagged on upload as needing
approval; that is the justification box on Submission Options, not an error. It
is routine for a packaged Win32 executable. If a justification for
`broadFileSystemAccess` is still saved there from the first submission, clear it.

**Privacy policy URL.** The listing answers yes to "uses personal information"
because the index stores search terms, so a privacy policy URL is required.
`PRIVACY.md` on `main` is that policy; merge changes to it before resubmitting.

## Listing

- **Category**: Developer tools
- **Description**: the README opening is a reasonable starting point
- **Screenshots**: at least one 1366x768. A terminal showing `f *.cs override`
  with results, and `-v` output showing directories scanned, demonstrates the
  point of the tool better than a description does.

## History

- **1.0.0.0** failed certification (12/03/2026): `broadFileSystemAccess` denied.
- **1.0.1.0** drops that capability; otherwise the same as 1.0.0.0.
- **1.0.2.0** adds the Start menu welcome page and `ceefind init powershell --install`.
