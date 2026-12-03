# Safety design

## Native boundary

The only writer is `AltiumGateway.Transition`. It constructs one native `IULB_LifeCycleStateChange` and submits a singleton list through `IEDMS_Vault.AddLifeCycleStateChanges`. The request contains the existing transition GUID, its existing destination state GUID, the selected revision GUID and the user's note. No setter on the item's stored lifecycle field, database query, content mutation, definition update or arbitrary DXP process is exposed.

Read operations use `edmsForceRefresh`; the revision read requests `eGetOption_GetAllItemRevisions`, `eGetOption_IncludeHiddenRevisions`, `eGetOption_ExcludeDeleted` and `eGetOption_ExcludeParameters`. The Components root is identified by name and its entire subtree is loaded through the native recursive folder API and every nested SubFolder object is unfolded. Item inventory is read per discovered folder and supported content type with before/after item-count comparisons. A truncated or inconsistent folder response aborts the scan instead of enabling a partial result. Only accessible, non-deleted content can be enumerated; this is not an administrator-wide database dump or a transactional workspace snapshot.

The native folder count includes deleted item tombstones even when `ExcludeDeleted` is requested. Discovery therefore uses `IncludeDeleted`, verifies the complete paginated logical-item count, and removes items whose native `GetIsActive()` flag is false before reading revision histories. Histories still request `ExcludeDeleted`, and each item must remain active on reread. Deleted items are never candidates and are never restored or modified.

The active workspace comes from `EDP.Utils.GetDXPServerManager().GetEnterpriseVault()`, with a connected-server check. No first-installed-vault fallback or external credential storage exists. Workspace GUID, service URL and user GUID form the captured identity.

In version 0.1.6, an exact Revision ID uses `GetItemRevisionsByHRID`, verifies an unambiguous exact match, then reads that item's complete history. It never falls back to inventory scanning. Folder filtering uses GUIDs from the validated Components tree and includes selected descendants. Both query modes verify item folder membership and workspace identity; a stale selector from another workspace/user is rejected. Queries remain read-only.

## Preconditions

1. All GUIDs are well formed, revisions are unique, belong to their parent item, and the native latest GUID belongs to the returned full history.
2. The content type is exactly Component, Symbol or PcbComponent (footprint).
3. The candidate is not the native latest revision and is not already named Obsolete. The active native workspace user must satisfy the actual revision, operation and transition permission checks described in [WORKSPACE_PERMISSIONS.md](WORKSPACE_PERMISSIONS.md), or the documented workspace administrator override. Unknown rights block selection.
4. Exactly one state named Obsolete exists in the item's lifecycle definition; exactly one direct transition links the current state to it in that same definition. Multi-step routes and ambiguous states are blocked.
5. Component retirement ignores project usage. For a symbol or footprint, each non-Obsolete parent must be an eligible, explicitly selected revision. The plan processes parents first and skips any model with a missing prerequisite or a dependency cycle.
6. Before each write, the extension rereads the revision and checks that any model dependencies are now Obsolete. An intent record is flushed to disk. The native writer rereads eligibility and session identity before submitting the event.

The server still decides whether the current principal may perform the native transition. No permissions, definitions or administrative settings are changed by the extension. Actual server-side lifecycle validation behavior must be checked in a sandbox installation; compilation alone is not evidence of full equivalence to every Explorer validation workflow.

## Postconditions and interruption

An accepted response must identify exactly one requested revision and target state. A force-refreshed read must show the selected target state. Every other revision present in the before-snapshot, including the then-latest revision, must still exist with its original state. The selected revision must still be non-latest and the workspace/user must be unchanged. A verified journal record is then flushed.

A revision blocked before submission is skipped. A native refusal can be skipped when a failed singleton result identifies the submitted event and a fresh read confirms that the revision states stayed the same. The report lists each skip and its reason. A timeout, ambiguous acknowledgment, changed identity, audit failure or failed verification stops the batch. Review the native revision timeline for an `intent` with neither a `verified` nor a `skipped` event before a manual retry.

The cancel button is processed between native operations, never by aborting an in-flight server mutation. All SDK calls remain on Altium's UI thread. The UI disables scan, selection, apply and closing during work to prevent reentrancy; it pumps messages at progress boundaries, after which identities and snapshots are checked again.

The modeless window retains rows after every batch. Only a durably audited verified transition marks a row Obsolete. Attempted but unverified rows stay blocked; unattempted rows can be submitted through a new preflight/confirmation. Refresh list rereads only displayed item GUIDs and reevaluates state and latest-revision eligibility. Keeping the list does not bypass any write guard. A cancelled confirmation creates no lifecycle request and preserves selection.

## Limits requiring operational validation

- No server-side atomic compare-and-swap or lock covering revision deletion/restoration and transition is exposed by the SDK interface used. Another client can race after the final read. Prevent concurrent lifecycle-definition edits, revision deletion/restoration and dependency edits for the affected items during execution.
- `GetLastItemRevision` and the all/hidden-revision response must be compared with Explorer's complete history in the target Designer/workspace version, including planned and inapplicable latest revisions.
- Model parent links can be filtered by access rights. Cross-workspace or unreadable parents that the server does return block the affected symbol or footprint.
- Historical project usage, external documents and non-native model references may not be represented by the revision-link API. Obsolescence changes applicability warnings in designs that still use those old revisions; it does not update designs to a newer revision.
- The native SDK is proprietary and version-dependent. Compilation, EPD registration, deployed hashes, loading, the English branded window and a complete read-only scan through the connected Components hierarchy were verified locally. Independent reconciliation against Explorer and native transition behavior still require sandbox acceptance tests.
- Batches contain separate lifecycle events. Successfully verified events remain if a later one fails. Server audit records and the local journal preserve the per-revision trail.

The compiled package installer operates only on local extension files and `ExtensionsRegistry.xml`, whose role in native registration is described in [Altium Developer installation](https://www.altium.com/documentation/altium-dxp-developer). Its new-entry template follows the registration produced by the native Developer workflow. Payload and local dependency hashes are verified before deployment, other extension entries are compared for preservation, and managed files are backed up. It never loads the extension, contacts a workspace or invokes a compiler during installation. First-installation and update tests use isolated fixture registries and runtime files.

Version 0.1.8 parses the original bytes to locate the owned native Item but serializes only that Item. The original prefix and suffix are copied as raw bytes; the complete registry is never serialized. This retains the exact encoding/BOM, declaration, quote and entity spelling, attribute order, comments, whitespace and unrelated extension content. A new Item is inserted without removing original bytes, except that an empty self-closing root must have its closing delimiter expanded. Independent prefix/suffix hashes and a secondary structural comparison guard the staged file. The source hash is checked before replacement; a backup and a byte-span receipt are retained. CheckOnly verifies the same patch before any deployment. An existing damaged registry is not silently restored or normalized.

Since version 0.1.5, the installer copies the two hash-verified runtime DLLs from the release payload, not from an Altium Developer installation. The compiled 0.1.6 bundle is now attached directly to the original repository's public release. SDK sources, activation files and tickets remain excluded. Git source history and source archives contain no SDK binaries. The applicable Altium agreement continues to govern use of its runtime libraries; vendor notices are included with the bundle.

Sources: [Altium lifecycle management](https://www.altium.com/documentation/altium-designer/connected-workspace/items/managing-revision-lifecycle), [Altium items and revision notes](https://www.altium.com/documentation/altium-designer/connected-workspace/items), [Altium Developer installation](https://www.altium.com/documentation/altium-dxp-developer).
