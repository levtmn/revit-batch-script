# BIM-manager warning fixture mapping (26 October 2026)

Follow-up: [e51885ce](field-test-2026-10-26-dimension27.md) captures both actual failure IDs in Test_ALL, including the coordination warning. The one-run handoff below is historical and must not be repeated to obtain those IDs. Whole-dimension deletion is the only available instance resolution; owner approval for an automatic fallback is pending.

The owner supplied the following information from the BIM manager. It resolves the missing fixture paths from the .24 handoff; it is not a new native execution result or a change to the agreed warning actions in ТЗ v1.3.

| Owner's label | RSN source | Current evidence |
| --- | --- | --- |
| «Отсутствует связь» | RSN://revit/Test/Test_S2_R25.rvt | Missing-link TaskDialog_Unresolved_References / API 1002 already verified natively, including .23/15575a5e. No repeat is required. |
| «Удалить размер» | RSN://revit/Test/Test_ALL_R25.rvt | BIM-manager-reported dimension-warning fixture. Present in the specification and prior Test REST listings; native e51885ce now captures its Error GUID, DeleteElements availability and unavailable DetachElements; automatic policy remains pending. |
| «Просмотр координация» | RSN://revit/Test/AR/Test_S2_AR_R25.rvt | BIM-manager-reported coordination-review fixture. Prior native opening/save and missing-link TaskDialog are verified, but coordination delivery in this AR source is not. The coordination GUID is now captured in Test_ALL/e51885ce. |

The exact three paths pass the published .24 parser's syntax/uniqueness checks. Both prior containing-folder HTTP-200 responses in .23/15575a5e list the supplied filenames. This is historical availability evidence, not a fresh server query on 26 October. The development host has no direct access to the owner's Revit Server network.

Both .23 journals were reread from their full raw bytes. Their actual TaskDialog blocks contain TaskDialog_Unresolved_References / API 1002, including the AR model. Generic Coordination Model add-in registrations and a Coordination view-discipline setting do not prove the coordination-review warning. A model may raise multiple warning types; which appear can depend on loading/opening conditions, but that explanation remains an inference until the new capture.

«Удалить размер» is retained as the supplied fixture label, not used as a rule action. ТЗ §9.1 specifies the dimension-reference message and «Удаление опорных объектов». No automatic deletion of a complete dimension, resolution selection or caption-based rule is enabled from this shorthand. The actual failure GUID, localized message, severity and available/permitted resolution must first be captured in the .24 TXT.

## Next bounded handoff

Use the existing published .24 binaries and Inspect-Messages.cmd, with **RSN://revit/Test/Test_ALL_R25.rvt** explicitly pasted at the source prompt instead of Enter. This replaces the formerly proposed Test_S2 control: it exercises the same new inspection pipeline using the newly supplied real dimension fixture. One native run and one TXT come before any subsequent coordination run or implementation decision. No package rebuild or new add-in version is needed; install .24 once only if it is not already installed.

The operation stays temporarily detached, Audit=false, all user worksets open, with all responses manual and no Save/SaveAs/synchronization. Use the exact already-agreed buttons only. If the displayed text/button differs, leave it open and export partial evidence; do not guess a destructive action. The source model is not saved by the diagnostic. Exact Russian steps: ПРОВЕРКА размеров.txt.

After reviewing that one TXT, plan the separate Test/AR/Test_S2_AR coordination inspection. Both native warning mappings/actions and full П13/П14 remain open. This update changes documentation only; source commit 2f532445ce39703fa36eeb06776c702f6b25793e, published ZIP and requirements v1.3 remain unchanged. Ignored evidence: artifacts/warning-fixtures-20261026/validation.json, reported-models.txt and parser log/profile.
