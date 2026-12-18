# Project rules for Claude

## What this is

ImageTextRecognition is a Windows Forms application that lets the user pick one or more image
files and prints the text recognized on them into a read only rich text box. The recognition
itself is not implemented here, it comes from the commercial NuGet package
[IronOcr](https://www.nuget.org/packages/IronOcr/). The repository is an application, it is
**not** published as a NuGet package: no `GeneratePackageOnBuild`, no push script. What is
shipped is an Inno Setup installer, attached to the GitHub release of its tag since version
1.0.6.0.

One solution `src/ImageTextRecognition.sln` with exactly one project:

- `src/ImageTextRecognition/ImageTextRecognition.csproj`, `OutputType` `WinExe`,
  `UseWindowsForms`, application icon `Text.ico`. There is no second project and there are no
  tests.

Layout inside `src/ImageTextRecognition`:

- `Program.cs`: `Main` with `[STAThread]`, starts the `Main` form.
- `Main.cs` plus `Main.Designer.cs` and `Main.resx`: the only form. `Main.cs` holds the language
  handling, the `BackgroundWorker` that runs the scan and the button and combo box handlers.
  `Main.Designer.cs` is generated code, its comments are German, leave them alone.
- `ImageOcrReader.cs` plus `IImageOcrReader.cs`: the wrapper around IronOCR. This is the only
  file that knows the OCR library, everything else talks to `IImageOcrReader`.
- `UithreadInvokeClass.cs`: the extension method `UiThreadInvoke` that marshals a call onto the
  UI thread. `RunFileScan` uses it to append to the rich text box from the worker thread.
- `GlobalUsings.cs`: all usings of the project.
- `languages/de-DE.xml` and `languages/en-US.xml`: the UI texts, copied to the output directory
  with `CopyToOutputDirectory=Always`.
- `License.txt`: copied to the output directory as well, the installer uses it as its
  `LicenseFile`.

Repository root: `README.md` (the only user documentation), `Changelog.md`, `License.txt` (MIT),
`Screenshot_DE.PNG` and `Screenshot_EN.PNG` (linked from the readme), `.gitattributes` and
`.gitignore`. `Setup/` holds the Inno Setup script and the batch file that publishes the
application, the installer it builds next to them is not tracked. There is no `Updating.md`, no
`HowToUse.md` and no `.github` folder.

## Build

```powershell
dotnet build src/ImageTextRecognition.sln -c Release
```

There are no tests, so there is no `dotnet test`.

- Single target framework `net11.0-windows` in the one project, no multi-targeting.
  `RuntimeIdentifiers` is `win-x64`, the application is Windows only by nature.
- All build properties live directly in `ImageTextRecognition.csproj`. There is **no**
  `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.6-1` for the first
  commit after tag `1.0.5`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/ImageTextRecognition.sln --source https://api.nuget.org/v3/index.json`.
- A restore that was aborted halfway, for example because the disk ran full, leaves an `obj`
  folder that makes every following build fail with `NETSDK1127 targeting pack not installed`.
  Delete `src/ImageTextRecognition/obj` and build again, the error is not in the code.
- Beyond the build, a behaviour change is verified by running the application and opening an
  image. Mind the license quirk below before judging an empty result box.

## Code conventions

Follow the surrounding code, it is consistent in every hand written file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
  Implementations of an interface member additionally carry `<inheritdoc cref="..."/>` and
  `<seealso cref="..."/>` pointing at that interface.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing `#pragma warning disable
  IDE0065` block, never at the top of a file. The editorconfig requires usings inside the
  namespace (`csharp_using_directive_placement=inside_namespace:warning`), which global usings
  cannot satisfy, that is what the pragma is for. Do not add other pragmas. The comment text in
  that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- `Main.Designer.cs` is the one file that does not follow this. It is designer output with a block
  scoped namespace and no file header. Do not reformat it by hand.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **IronOCR needs a license key outside of Visual Studio.** `IronTesseract.Read` throws
  `No License key found. IronOcr is not yet licensed for use outside of Visual Studio.` unless
  `IronOcr.Installation.LicenseKey` is set. Nothing in this repository sets it, so the installed
  application cannot recognize anything, while a run started from Visual Studio works. Judge an
  empty result box by that, not by the code. This is an open point, not a bug that a code change
  in this repository can fix.
- **The OCR language follows the combo box.** `ImageOcrReader.GetOcrLanguage` maps the language
  identifier of the selected UI language, so `de-DE` reads with `OcrLanguage.German` and
  everything else with `OcrLanguage.English`. Only German and English data ship, English comes
  from `IronOcr.Assets.dll`, German from the `OcrData/German.ocrdata` file that the package
  `IronOcr.Languages.German` copies to the output directory. Adding another UI language without
  adding its OCR data would silently read that language with the English model.
- **`IronOcr.Languages.German` is stuck at 2020.11.2 on purpose.** That version really is the
  newest one of that package id, the language packs were discontinued while `IronOcr` itself
  moved on to yearly versions. `dotnet list package --outdated` therefore never lists it. The
  transitively resolved `IronOcr` is pinned to the same old version through it, updating IronOCR
  means dropping the language pack and reworking `ImageOcrReader`.
- **`System.Drawing.Common` must not be referenced.** The old IronOCR pulls a vulnerable version
  of it in transitively, which used to fail the build through `NuGetAudit`, so up to version
  1.0.5.0 the package was pinned with a direct reference. On `net11.0-windows` NuGet prunes
  packages that the framework itself provides, `System.Drawing.Common` and
  `Microsoft.Win32.SystemEvents` among them, so the vulnerable version never reaches the graph.
  A direct reference now fails restore with `NU1510 PackageReference will not be pruned`. The
  reference was removed in 1.0.6.0, do not add it back.
- **`Application.ProductName` and `Application.ProductVersion` build the window title.**
  `InitializeCaption` writes something like `ImageTextRecognition 1.0.6+Branch.master.Sha...`
  into `Main.Text`, so the title changes with every commit. The designer sets
  `Image Text Recognition`, that value is only visible in the designer.
- **The language chain at startup is order sensitive.** `InitializeLanguageManager` sets `de-DE`
  **before** the `OnLanguageChanged` handler is attached, so that call fires no event. The button
  only gets its caption because `LoadLanguagesToCombo` sets `SelectedIndex = 0` afterwards, which
  raises `SelectedIndexChanged`, calls `SetCurrentLanguageFromName` and only then fires
  `OnLanguageChanged`. Reordering the three calls in the constructor leaves the button unlabeled.
- **`GetWord` returns `null` for an unknown key** and does not fall back to another language. A
  new text therefore has to be added to **both** language files, otherwise one of them shows an
  empty string.
- **`files` is a `Dictionary<string, string>` used as a list.** The values are never written and
  never read, only the keys, which are the selected file names. `RunFileScan` iterates it with
  `foreach (var (key, _) in this.files)`.
- **The result box is never cleared.** Every scan appends to what is already in
  `RichTextBoxResult`, separated by a line of dashes. That is intended, the box is the log of the
  session.
- **The Changelog entry of 1.0.5.0 is wrong.** It says "moved to Net9.0", but the commit
  `2e1fdb1` never touched the target framework, the release shipped `net8.0-windows`. The entry is
  left as it is, it is history. Version 1.0.6.0 is the one that really moves the framework, and it
  moves it from 8.0 to 10.0.
- **The file name `UithreadInvokeClass.cs` does not match the class `UiThreadInvokeClass`.** Even
  the copyright header inside the file writes `UiThreadInvokeClass.cs`. Only the file name on disk
  has the lower case `t`. Renaming it is a git rename for a cosmetic gain, it was left alone.
- **The installer is not in the repository any more.** Up to version 1.0.5.0
  `Setup/ImageTextRecognition-Setup.exe` was tracked with `git add -f` against the `*.exe` rule of
  the `.gitignore`, and every release added another 95 MB to the history, which is why the
  repository is at roughly 760 MB. Since 1.0.6.0 the installer is attached to the GitHub release
  of its tag instead. It has to be, a self contained build produces 128,7 MB and GitHub refuses
  any file above 100 MB, while a release asset may be up to 2 GB. Do not `git add -f` it again.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`src/ImageTextRecognition.sln.DotSettings`** is tracked and holds nothing but a ReSharper
  user dictionary with the single word `H_00E4mmer`. Leave it alone.
- **`.gitattributes` sets `* text=auto`** and every rule of the Visual Studio template below it is
  commented out. Any binary file that git must not normalize needs its own rule.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.6.0 (2026-08-13)** : Short description.`
3. Set `MyAppVersion` in `Setup/ImageTextRecognition-Setup.iss` to the same four part version.
   Keep the UTF-8 BOM and the CRLF line endings of that file, see below.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.6`, `1.0.5`, ...). The
   existing tags are lightweight tags, create new ones the same way. **Tag before building the
   installer**, otherwise GitVersion burns a prerelease version like `1.0.6-3+Branch...` into the
   shipped executable.
6. Run `Setup/build-setup-files.bat`. It deletes every `bin` and `obj` below `src`, publishes the
   application self contained for `win-x64` into `src/ImageTextRecognition/bin/publish` and
   removes the `*.pdb` files.
7. Compile `Setup/ImageTextRecognition-Setup.iss` with `ISCC.exe`. The output goes to
   `Setup/ImageTextRecognition-Setup.exe`, which stays untracked, the `.gitignore` covers it.
8. Push the commits and the tag.
9. Create the GitHub release for the tag and upload the installer as its asset. There is no `gh`
   on this machine, so the REST API does it with the token that the Windows Credential Manager
   already holds for `git push`:

   ```powershell
   $c = "protocol=https`nhost=github.com`n`n" | git credential fill
   $token = ($c | Select-String '^password=').ToString().Split('=', 2)[1]
   ```

   Then `POST /repos/SeppPenner/ImageTextRecognition/releases` with the tag name, followed by an
   upload to `https://uploads.github.com/repos/.../releases/<id>/assets?name=...` with the content
   type `application/octet-stream`. Never write that token into a file and never print it.

The version in the `Changelog.md` has four parts (`1.0.6.0`), the tag has three (`1.0.6`).

The `.iss` is UTF-8 **with** BOM. Inno Setup 6 only reads a script as UTF-8 when a BOM is present,
without one it uses the system code page and turns `Hämmer Electronics` into
`HÃ¤mmer Electronics` in the installer metadata. Any editor that saves "UTF-8 without BOM" breaks
that, check the bytes after touching the file.

`build-setup-files.bat` navigates with relative paths (`cd ..\src`). In an environment where
`NoDefaultCurrentDirectoryInExePath` is set, cmd does not search the current directory, so it has
to be called as `call .\build-setup-files.bat` from inside the `Setup` folder. A double click or a
normal console is not affected.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies, the language XML files) always use real umlauts and
  ß, never ASCII transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and
  configuration keys stay unchanged where umlauts are technically undesirable.
