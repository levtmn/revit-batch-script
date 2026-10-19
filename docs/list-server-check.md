# List-to-REST diagnostic (.12)

Implements the next bounded Stage 2 increment after the .11/.11.1 format-only Windows gate. Requirements remain ТЗ v1.3 §§4, 5.1, 5.2; this is a separate diagnostic entry point, not the full §5 launch flow or complete П03 acceptance.

`Check-List-Server.cmd`, `--check-list-server [list path]`, menu 11 run before environment/Revit checks and never create a Revit process or result RVT. Default input contains only the two previously tested `RSN://revit/Test/Test_S1_R25.rvt` / `Test_S2_R25.rvt` models, one group. No add-in installation is needed for this command. The existing native Probe paths retain their anonymous, simplified precheck and model behavior.

## Availability algorithm

- Reuse BatchListParser's immutable single-read bytes, physical line numbers, groups and normalization. Invalid format never reaches HTTP. Rejected lists are prompted again; attempts retain exact bytes and metadata.
- Group hosts case-insensitively, GET serverProperties once per host/check attempt, require a JSON object. Failed/malformed liveness leaves that host unverified and does not prevent independent host checks.
- Cache each containing/ancestor folder reply once per host/attempt, including errors. Escape individual path segments and join with `|`; use `|` for root. Successful containing-folder listings use only Models[].Name, compared ordinal-ignore-case. A folder with an RVT-like name is not a model. Log available nonnegative integer ModelSize; missing/invalid size stays null rather than an invented estimate.
- Only a containing-folder HTTP 404 starts an upward ancestor walk. The first readable ancestor's Folders[] can prove an absent next segment; an existing segment, unreadable root, malformed listing or failed HTTP cannot prove absence. Never descend, list unrelated siblings recursively, access internal server files or retry automatically. Root-model 404 stays unverified.
- Bad status, schema, UTF-8/JSON, timeout or >4 MiB response stays unverified with a reason. Models/Folders entries must have nonempty string names before absence may be inferred. Log request ID, URL, status, elapsed time, bounded body and authentication/proxy policy. Responses and existence are snapshots, not guarantees of subsequent Revit opening.
- Missing models take priority over unavailable service and return to the file prompt; there is no bypass of confirmed absence. Otherwise choices 1/2/3 mean retry / accept unresolved checks / cancel. Retry rereads settings and reruns all checks against the same list bytes. Bypass retains found models and unverified models separately; it never deletes a model from the future plan or claims it exists. Exact required checked/unchecked/partial summary follows acceptance. For a host with mixed folder outcomes, per-model facts retain the partial coverage and the host's summary marks the unresolved check as skipped.

## Transport and credentials

Reuse RestProbe with a typed status/body/error reply; legacy Request still returns successful body/null and legacy Probe calls remain anonymous. serverHosts is an explicit contact allowlist. restEndpointTemplate is the fallback, restEndpointTemplates supplies case-insensitive per-host overrides. Endpoints must be HTTP(S), same RSN host, without user-info, query or fragment. Redirects are disabled. Header values are ASCII and Operation-GUID is fresh per request. HTTP timeout is clamped 1–60 seconds for headers and bounded body reading.

Only the new diagnostic opts into UseDefaultCredentials, and only for explicitly configured restCredentialHosts (empty by default). There is no automatic RSN.ini import in this increment; the requirement's configured-allowlist route is used. No passwords or credential objects are stored. Invalid endpoint user-info/query/fragment are excluded from settings evidence. Proxy use follows restUseProxy and records direct or scheme/authority only, excluding proxy user-info. Earlier field observations establish anonymous/direct access on the three configured aliases; authenticated/proxied deployment behavior remains unverified.

## Durable evidence

LocalAppData/RevitBatch/logs/<RunId>/_logs contains run-plan.json (diagnosticOnly, revitStarted=false), build-info.json, list-attempt-NNN.txt, accepted list.txt, list-server-check.json and list-server-check.events.jsonl. JSON records every parsed input and REST attempt, settings/reload errors, per-model status/reason/size and terminal outcome. launcherStarting carries the bootstrap path for the existing exporter; distinct start/completion/cancel/failure events allow incomplete export without a false native-ready warning. TXT includes all attempts/HTTP events and boot log. Atomic JSON checkpoints supplement flushed append-only events. The post-exit wrapper sidecar is created after the initial TXT; do not infer its observed exit code from the report.

## Validation and remaining gates

Validation: 98/98 independent test groups pass; exact 25.1.0.44 add-in compilation passes with zero warnings/errors. Two Linux CLI smoke runs (direct flag and menu 11 + Enter) each produce a verified TXT after exactly serverProperties + one shared-folder GET against loopback, with no Revit PID/RVT. These are local harness results; Windows CMD and the real service remain untested for this increment.

Independent tests cover multi-host/order/cache/size, folders versus models, 404 ancestors and ambiguous paths, malformed lists/JSON/schema, HTTP failures, escaping, settings reload and snapshot retention, mixed missing/unverified precedence, bypass/cancel/EOF/interrupted export, boot inclusion, real loopback HTTP through the complete command, redirects, credential policy, endpoint secret exclusion and body bounds. They do not prove the target Windows shell, real IIS path filtering, credentials or server deployment behavior. Exact Revit API compilation is a compatibility check only; this command does not use that API.

Owner handoff: `ПРОВЕРКА сервера.txt`, one Enter-default run and one returned TXT. Do not repeat the completed parser/native model/failure/content gates. A field pass closes only this bounded diagnostic. Remaining: absent-folder/IIS cases on the real service, full input-to-naming/confirmation/queue wiring, saved UI defaults, remaining Stage 1 native variants, two-process proof, warning rules, full parallel launch and П01–П19 acceptance.
