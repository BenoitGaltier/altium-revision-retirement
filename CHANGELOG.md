# Changelog

## 0.1.10 — 3 December 2026

- Ignore project usage when evaluating old component revisions for retirement. Lifecycle changes target only components, schematic symbols and PCB footprints.
- Skip a blocked revision and continue with eligible selections. Keep dependency checks for symbols and footprints and process selected parent revisions first.
- Show per-revision skip reasons in the confirmation and the batch results. Keep the results visible in the main window and record skips in the audit journal when a batch runs.
- Continue after a native refusal when it identifies the submitted event and a fresh read verifies the unchanged revision states. Stop on an uncertain request, session change, audit failure or failed verification.

## 0.1.9 — 18 November 2026

- Fix the global permission lookup behind the 0.1.8 message "cannot resolve Library / Move revision between lifecycle states". Read the ACL of Altium's native lifecycle operation GUID directly, instead of enumerating the administrative operation tree and matching English names. Verify the identifier against the installed vendor SDK constant.
- Preserve native ACL request failure details and distinguish an unavailable ACL from unresolved principals/group membership after a successful read. Redact credential-like values and URLs and bound diagnostic messages; retain the reasons in the existing local scan report.
- Treat an unavailable organization identifier as unknown only when evaluating an organization grant. Keep configured permission refusals, approval requirements, latest-revision protection and write-time rechecks.
- Add direct-query, error-reporting, redaction and vendor metadata contract checks. Publish the full compiled installer and English documentation; no additional runtime library or bridge is required. A live check from the affected account remains pending.

## 0.1.8 — 17 November 2026

- Replace the generic vault write-capability check with native workspace identity, revision edit access, global operation ACL and transition ACL checks. Resolve configured users, groups, organization, Owner and Collaborator; distinguish refusal, unverified rights and approval workflows. Reread permission context before each lifecycle event.
- Patch only the extension's owned XML Item, retaining the original registry's surrounding bytes and native structure. Never serialize the complete registry. Verify prefix/suffix hashes, retain concurrency and rollback guards, and record the exact byte span and original/result hashes.
- Make CheckOnly validate the planned XML patch in memory. Preserve existing unknown extension fields and unrelated registrations; reject duplicate/conflicting identities.
- Add workspace permission and rights-revocation tests, exact-byte installer tests across encodings/newlines and full-install preservation checks. Update the English documentation and prepare the compiled installer with bundled Altium runtime DLLs.
- Native acceptance for the affected user's permissions and workstation remains pending. This release does not automatically repair an already damaged registry or establish the cause of the earlier Vault Explorer warning.

## 0.1.7 — 11 November 2026

- Fix installation failures reporting "Another extension registration would change" when existing registrations contain XML carriage-return, line-feed or tab character references. Preserve these values during serialization instead of bypassing the preservation check.
- Read the registry using its XML declaration/BOM rather than the PowerShell text encoding. Preserve accented metadata, significant whitespace, comments, namespaces and mixed content; retain the declared output encoding.
- Compare every unrelated registry node and attribute with case-sensitive equality. Bind the concurrency check to the original registry read and retain rollback and atomic replacement.
- Include the XML helper in the compiled package and report an incomplete download before any target writes. Suggest administrator privileges only for actual permission failures.
- Add regression tests reproducing the 0.1.6 failure, Unicode/encoding cases, real unrelated changes and concurrent registry edits. Publish the complete installer and bundled DLLs in the original repository.

## 0.1.6 — 9 November 2026

- Open one modeless management window. Running the command again activates the existing window and retains its results.
- Find an item by its exact Revision ID through the native SDK and read all its superseded, non-Obsolete revisions. A populated ID takes precedence over a scan; missing IDs never trigger a fallback scan.
- Add a checked Components folder tree. Folder selections include descendants and constrain both scanning and Revision ID lookup; names are displayed with their full hierarchy.
- Keep the result list and unattempted selections after confirmation cancellation, successful batches, interruptions and errors. Verified Obsolete rows remain visible, unchecked and disabled; uncertain attempts remain visible and blocked.
- Add Refresh list to reread only the displayed items, without rediscovering the entire workspace inventory. Every later batch still performs full eligibility and latest-revision checks.
- Extend isolated safety and UI coverage and update the English guide. Package the compiled extension with bundled runtime DLLs; install it locally after approval and verify all nine payload files. Native acceptance of the new lookup and modeless workflow remains pending.
- Mark 0.1.6 as the latest release in both the public source repository and the private Fluidra package repository.
- Attach the complete compiled installer and SHA-256 file directly to the original repository's 0.1.6 release for download without a GitHub account. Update download links and package documentation; keep the compiled extension DLL unchanged.

## 0.1.5 — 6 November 2026

- Include the unmodified Altium.SDK.dll and Altium.SDK.Interfaces.dll runtime assemblies in the compiled Windows package, with vendor notices and per-file hashes.
- Remove the target-PC Altium Developer/SDK dependency and custom SDK path option. Installation uses only the bundled payload and preserves other SDK or Altium system libraries.
- Verify first installation without an Altium Developer folder, corrupted or missing bundled DLLs, and independence from unrelated local SDK versions. Add an isolated real-assembly/UI load probe.
- Keep SDK sources, tickets, license credentials and SDK binaries out of source archives and Git history. Runtime redistribution remains governed by the applicable Altium agreement.
- Host the complete runtime bundle in a private repository for authorized internal Fluidra users; keep vendor binaries out of the public source repository and its releases.

## 0.1.4 — 6 November 2026

- Publish a compiled `windows-x64.zip` release with `Install.ps1`. Target PCs do not compile code, open EPD projects or need an IDE or SDK ticket.
- Create or update only this extension's local native registration, preserve other entries, verify installed hashes and retain backups. Restore managed files if deployment fails before registration replacement.
- Check the local proprietary Altium runtime libraries against the build-reference hashes; name missing or incompatible dependencies and explain how to obtain or select them. Libraries and tickets are excluded from releases.
- Add read-only `-CheckOnly`, explicit target/SDK paths, and clear guidance when a source archive is downloaded instead of the compiled installer.
- Fix XML path assignments and native build argument quoting under Windows PowerShell 5.1, including paths with spaces. Keep source-only packaging independent of a native SDK build.
- Add 19 isolated installer and packaging tests, including first installation without compilation, updates, .NET/runtime dependency checks, integrity checks, rollback, registration conflicts and preservation of other extensions. Update the English guides.

## 0.1.3 — 3 November 2026

- Identify Components as the explicit library root and read its complete recursive subtree before scanning items.
- Unfold every nested native SubFolder object and validate its parent chain. Add regressions covering four hierarchy levels and the five-entry SDK response.
- Include older Draft revisions in all three content kinds. Select them according to existing lifecycle transitions and permissions, without requiring a release timestamp.
- Read logical item inventory through the paginated native SDK API and combine flat and embedded revision collections when loading full histories.
- Match native item counts that include deleted tombstones, then exclude inactive items before reading histories or showing candidates. Retain count and page-coverage checks.
- Record the active workspace and complete folder/item/revision totals in local scan diagnostics.
- Keep the completed inventory totals visible in the window and verify a read-only native scan returning old Draft revisions for all three supported content types.
- Use the SDK's seconds-based wait parameter for a 60-second result timeout.

## 0.1.2 — 3 November 2026

- Fix the native scan error `No folders specified`: remove the synthetic empty root folder and query only actual folder GUIDs returned by Altium.
- Move inventory enumeration into a tested coordinator with explicit GUID validation, duplicate detection and complete-response checks. Cross-check zero counts against native item queries and use Altium-formatted uppercase GUIDs at the SDK boundary.
- Translate all controls, columns, status messages, eligibility reasons, errors and confirmation text to English.
- Add local scan diagnostics and regression tests for folder queries and the English interface.
## 0.1.1 — 3 November 2026

- Add the official Fluidra wordmark and an English explanation of workspace scope and latest-revision protection in the main window.
- Add an English user-guide link in the window and English descriptions, help and Fluidra thumbnails in Altium's local extension registration.
- Add a complete English user guide covering installation, control translations, selection, dependency handling, audit journals, troubleshooting, updates and removal.
- Generate EPD installation paths for the correct Altium Extensions folder and keep builds local even after Altium Developer rewrites the project's output path.
- Add a deployment script with runtime hash checks, local backups, a closed-Designer guard and preservation checks for other extension registrations.
- Verify native registration, deployment, loading and window opening with Designer 26.11.1.28. Keep real lifecycle writes subject to the sandbox acceptance procedure.

## 0.1.0 — 3 November 2026

- Initial standalone native extension with component, symbol and footprint revision selection.
- Protect latest revisions, respect existing direct transitions, check native parent references, and journal each attempted and verified transition.
- Add 33 isolated safety tests and Windows CI.
