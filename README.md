# Altium Revision Retirement

Standalone C# extension loaded directly into Altium Designer. It finds superseded **component, schematic symbol and PCB footprint revisions** in the active workspace, lets you select them individually or together, and requests their existing lifecycle transition to **Obsolete**.

**Latest release [0.1.10](https://github.com/BenoitGaltier/altium-revision-retirement/releases/latest).** Project usage no longer blocks retirement of a superseded component revision. The extension skips individually blocked revisions, processes eligible changes, and lists the reasons in the batch results. The compiled Windows package includes the two Altium runtime DLLs. Target PCs need Altium Designer and .NET Framework 4.8.

## Install the compiled release

**Startup issue under investigation:** a workstation that previously opened Explorer reports "Could not start Vault Explorer" after installing 0.1.7. Preserve the current registry and installer backups before changing the installation. See [local diagnostics and isolation steps](docs/DIAGNOSTICS.md). The cause is not yet established.

Download **[altium-revision-retirement-0.1.10-windows-x64.zip](https://github.com/BenoitGaltier/altium-revision-retirement/releases/download/v0.1.10/altium-revision-retirement-0.1.10-windows-x64.zip)**, extract it, close Altium Designer, and run this command in the extracted folder. No GitHub account or repository invitation is needed to download the package:

```powershell
.\Install.ps1
```

The installer validates the extension, `Altium.SDK.dll` and `Altium.SDK.Interfaces.dll` bundled in the release, then copies them into this extension's own directory. No local SDK is consulted or downloaded. Vendor notices are included; SDK sources, tickets and license credentials are excluded. Source archives do not include SDK binaries.

It creates or updates only this extension's local native registration, backs up its managed files and registry, and preserves other extension entries. Restart Designer and use **Tools → Revision Retirement…** in a schematic/PCB editor. The fallback is **Run Process** with **`AltiumRevisionRetirement:Manage`**.

Use `Install.ps1 -CheckOnly` to verify prerequisites and bundled files without changing installed files. See the [English installation instructions](docs/INSTALLATION.md) for downloaded-script warnings, selecting another Altium instance and backups; the [user guide](docs/USER_GUIDE.md) covers operation and removal.

The current installer also verifies the XML patch in memory. It copies the original bytes around this extension's Item instead of rewriting the registry, and retains a byte-span/hash receipt. Workspace rights are read in the running extension, with separate messages for a confirmed refusal, required approval and an incomplete verification; see [workspace permission checks and native acceptance limits](docs/WORKSPACE_PERMISSIONS.md).

GitHub's automatic **Source code** downloads contain the development project, not the compiled installer. Developers can run `scripts/package.ps1` with a licensed local SDK to build the compiled release and source ZIP, or `scripts/package.ps1 -SourceOnly` to create a source archive without a native SDK build. `scripts/build.ps1` remains a developer command and supports `-AltiumSdkRoot` for a custom SDK path. Installation never invokes it.

![Offscreen UI preview with sample data, not a live workspace](docs/ui-preview.png)

Folder scanning starts at the workspace's **Components** root and loads its complete recursive folder tree before reading items in the selected branches. An exact Revision ID bypasses that inventory and reads the matching item's history directly. Older `Draft` revisions are included; selection depends on permissions and the existing direct transition to Obsolete, without requiring a release date.

## Use

1. Connect to the intended workspace in Designer and open the modeless extension window. You can continue using Designer while it remains open; running the command again returns to the same window.
2. Optionally choose **Folders…**, then enter an exact **Revision ID** and click **Search** to list all older non-Obsolete revisions of that item. Leave the field blank and choose **Scan** to inventory the selected folders instead. Folder selection includes subfolders and applies to both modes. Insufficient permissions and missing/ambiguous direct transitions remain visible with a blocking reason.
3. Select individual rows or **Select all** (all rows with a valid direct transition). The latest revision of every item is excluded even if hidden, planned or already Obsolete.
4. Choose **Set selected revisions to Obsolete…**. Project references are ignored when checking components. A model referenced by a non-Obsolete parent is skipped unless that parent is itself eligible and selected.
5. Review the eligible revisions and the reasons for any skips. Enter a lifecycle change note and confirm. The extension processes selected parent revisions before their models.
6. Review the batch results. They show verified transitions, skipped revisions with reasons, and any unverified or unattempted changes. The rows stay visible and unattempted rows keep their selection. Use **Refresh list** to reread the displayed items.

A flushed CSV journal is written to `%LOCALAPPDATA%\AltiumRevisionRetirement\Audit`. Each attempted change has an `intent` entry before the SDK write. A fresh read confirms a successful transition or checks the states after an explicit Altium refusal. An uncertain write stops the batch. Check the revision's native Altium timeline before any manual retry.

## Development

```powershell
.\scripts\test.ps1      # safety engine, no Altium login or SDK needed
.\scripts\test-ui.ps1   # English interface, isolated sample data
.\tests\InstallerTests.ps1 # isolated compiled-installer and packaging tests
.\tests\RegistryPatchTests.ps1 # exact registry bytes across encodings and layouts
.\scripts\build.ps1     # full native extension, licensed local SDK required
.\scripts\package.ps1 -SkipBuild # compiled Windows ZIP + source ZIP + SHA-256 files
```

GitHub Actions runs the safety, folder-inventory, English-interface and installer tests on Windows. It does not compile the licensed native adapter or exercise a connected workspace. `src/AltiumGateway.cs` owns all SDK access; `src/RetirementEngine.cs` owns eligibility, dependency order and latest-revision guards. `src/RetirementForm.cs` owns selection and the confirmation dialog.
