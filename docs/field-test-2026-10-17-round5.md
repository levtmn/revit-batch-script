# Fifth archive review, 17 October 2026 UTC

Owner inputs, preserved unchanged under `/home/jinger`:

| Archive | Bytes | SHA-256 |
| --- | ---: | --- |
| Journals5.zip | 79,611 | d8af7f3087994977ca6e9728aa8059ebafe788d627bd5000c3fbeb32543503ea |
| logs5.zip | 25,176 | 5a90a82e32664fec4bb58877576fc221e6288e7deaf26b089222d746427eefe7 |
| RevitBatch5.zip | 99,425,545 | 407e5f890330cd2550b245cc1bfc422b274776c5c1061e024a508f300a8da9af |

The archives contain one cancelled prelaunch attempt, one completed Probe, its actual RVT/backup, and the full journal of that Probe session. There are no screenshots or separate manual-session journals. Extraction, decoded text and metadata evidence are in ignored `artifacts/field-20261017-round5/`. Raw models, journals and manifests are not committed. This review adds no executable change; keep v0.1.0-diagnostic.4.

## Probe repeats guarded release successfully

RunId `3b0aad4e5afc4e80b3415553274fcabb`, PID 15380, build 03ef85eec652, Revit 2025.1 / 25.1.0.44, user Talan. Source `RSN://revit/Test/Test_S1_R25.rvt`; detach, Audit=false, all user worksets closed. Result: `C:\revittest\Revit_Batch_2026.10.17.19.19.04\Test_S1_R25_отсоединено.rvt`.

Process starts 14:19:04.055Z, ready at 14:19:17.841Z (about 13.79 seconds); probeCompleted at 14:19:31.502Z. OpenAndActivateDocument takes 6849 ms, SaveAs 6563 ms, RelinquishOwnership 199 ms. afterSave shows the new central path, IsWorkshared=true, IsDetached=false, IsModified=false, and Talan owning worksets 0 and 183. afterRelinquish keeps both sets closed and the document unmodified; both Owner strings are empty and IsEditable=false. modelVerified and the terminal savedVerified result agree. This is the second closed-workset release success on this implementation and the seventh successful single-model Probe across all reviews. It does not test all-open release.

The output root is again selected from preferences with rawInput="" and usedPreviousPath=true. REST serverProperties on all three configured aliases and the model-folder check return 200. The separate RunId `3760dfa7cc2e4c5a9d699902157069f3` reaches model-found precheck, then cancelled at confirmation (14:18:23.919Z); it has no launched session. Do not classify that explicit cancellation as an executable failure or another Probe.

## Manual loading and 3D now have command evidence

The full journal.0033 belongs to PID 15380's Probe session. After the Probe returns, the owner opens Worksets (decoded line 3301), presses «Открыть, Control_Revit_PartitionsLoad» at 19:20:04.859 and 19:20:12.113 local time (3340–3341 and 3355–3356), then OK (3358–3359). The second selection explicitly names «Рабочий набор 1»; the first selected row is not identified. Neither MakeEditable nor MakeNoneditable is executed in this journal. This is the correct loading action, unlike the round-four ownership toggles. The actual control identifier is PartitionsLoad; do not assume its name is PartitionsOpen when searching later journals.

At 19:20:47.546 the owner invokes ID_VIEW_DEFAULT_3DVIEW (3473). The «Стандартный 3D вид» transaction succeeds, and `{3D - Talan}` activates (3478, 3501). This confirms the commands/activation in the existing saved document, not visual geometry correctness or exact loading state of both rows. No screenshots or element counts are present. At 19:21:22.466 TaskDialog_Save_File returns No/IDNO and the document closes (4023–4032). The new unsaved 3D view is not required to be present in the returned RVT.

There is no intervening document close/reopen, File > Open, or Recent-files document-open command between Probe completion and these manual actions. The returned evidence therefore does not yet establish persisted ownership or actual default workset loading on reopening. A separate reopening outside this journal, if performed, needs its own journal. Use the already saved result for that control; another Probe is unnecessary because this session did not perform the previous ownership toggles.

## Actual RVT and backup inspected independently

The RVT is 51,949,568 bytes, SHA-256 `118da0e6edfd425f7788812425d2548f540279ebdc255a320be0fabe83d3a44d`. Its OLE BasicFileInfo embedded text states Worksharing=Central, Username empty, Format=2025, and Central Model Path/Last Save Path equal to the new output path. These findings independently confirm stored central identity/path rather than relying only on the live document snapshot. Empty BasicFileInfo Username is not a per-workset Owner readout.

BasicFileInfo also contains raw `Open Workset Default: 2`. This serialized field is not interpreted as a public SimpleWorksetConfiguration enum value: no mapping from this private file field to that API enum has been established. The implemented SaveAs call sets AllEditable for this option, but actual UI defaults still require reopening. Do not claim either a verified default or a defect solely from this raw number.

All 13 OLE streams match the corresponding returned backup files byte for byte: BasicFileInfo, Contents, Formats, ContentDocuments, DocumentIncrementTable, ElemTable, History, Global data, PartitionTable, Partitions/8, ProjectInformation, Preview and TransmissionData. This establishes consistency of the returned save/backup, not per-workset element preservation against the source. The latter needs an all-open source/output API comparison; binary size or a valid container cannot substitute for it. The central's .slog separately records RelinquishAllMine/CommitWS at 19:19:31.298–31.483, corroborating the release operation against this new central. Internal STC entries at 19:19:30 are part of SaveAs into this result; they are not evidence of an added SynchronizeWithCentral call against the RSN source.

## Diagnostic integrity and environment

Session sequence 1–16, session-launcher 1–4, launcher 1–14 and cancelled launcher 1–15 are contiguous. RunId, build, PID/claim/start identities and terminal result agree. The four unique module hashes cover all five build-info module paths (Core is repeated for the add-in) and match observed launcher/installed add-in files. Build-info matches the release package byte for byte; installed RevitAPI/RevitAPIUI hashes match private compile inputs. Duplicate AppData/output launcher events, environment, build-info and settings are byte-identical; the initial directory contains the expected run-location pointer.

Full journal.0033: Windows-1251, 526,484 bytes, 4430 decoded lines, no U+FFFD; SHA-256 `634447185611c5105f87a7b7338498f320fa83eb52fdf96b331ce4f834e0023f`. TXT raw journal: 404,603 bytes, SHA-256 `ac4935ea4f3f7b01ba3439bb2074adc0fee8891af377e9d95bc58d007d43fd9d`; digest matches, and those bytes are an exact prefix of the full journal. Automatic export occurred before later manual work; it correctly remains a snapshot rather than capturing future actions. The standalone journal provides that later evidence.

Known Collaborate MethodAccessException/TypeLoadException recur (1947, 2468, 3502). Collaborate/CollaborateDB remain 25.0.2.419 beside core/DocumentManagement 25.1.0.44. The session continues through saving, loading commands, 3D activation and normal exit. No environment repair is attempted or claimed. No new RevitBatch failure is evidenced.

## Next gate

Record a controlled disk reopen of the existing 19.19.04 result through File > Open, with Create New Local/Detach/Audit disabled and offered workset defaults left unchanged for the initial observation. Capture owners and loading state before changing anything, then load both sets and inspect a populated plan/3D. Return the journal of that reopening and screenshots. Do not repeat the same save just to produce another archive. The more complete next diagnostic implementation should compare source/output element counts and identities per workset with all sets loaded, reducing dependence on manual observations. All-open relinquishing and sequential/two-process proof remain later gates; Stage 1 and П01–П19 are not complete. No unit/build rerun is needed for this documentation-only review.
