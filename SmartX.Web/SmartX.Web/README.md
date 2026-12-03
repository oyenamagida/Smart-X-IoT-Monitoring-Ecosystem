# SmartX.Web

Blazor Server (.NET 10) frontend for Smart-X. It talks to `SmartX.Api` **only over HTTP and SignalR**; there is no project
reference to the API. DTO shapes follow `API_CONTRACT.md` from the API repository.

| Module (main menu) | Status |
|---|---|
| Sensor Data Ingestion and Telemetry (Part 1: register, list, telemetry, EID dashboard) | active |
| Real-Time Command Stream and History (Part 2, page `/live`) | **active** |
| Network Topology and Mesh Routing | visible, disabled (Part 3) |

## Running it (order matters)

1. **API** - from the `SmartX.Api` folder: `dotnet run` (listens on `http://localhost:5181`). It seeds 7 power meters, 3 soil
   probes, 2 pumps, a valve and a relay.
2. **Simulator** - it is hosted inside the API and starts with it (`Simulator:Enabled` in the API's `appsettings.json`).
   It POSTs readings to `api/telemetry` every ~3 s, with occasional spikes/moisture drops and one silent device every ~2 minutes.
3. **Web** - from this folder: `dotnet run`, then open the URL printed in the console (see `Properties/launchSettings.json`).
   The first restore needs NuGet access (`Microsoft.AspNetCore.SignalR.Client`).

| What | URL |
|---|---|
| API | `http://localhost:5181` (Swagger at `/swagger`) |
| SignalR hub | `http://localhost:5181/hubs/telemetry` |
| Web home (menu) | `/` |
| Real-Time Command Stream and History | `/live` |
| Part 1 pages | `/sensors/register`, `/sensors`, `/dashboard`, `/telemetry` |

Configuration (`appsettings.json`): `SmartXApi:BaseUrl`, `SmartXApi:HubUrl`, and a `Live` section (feed capacity 200, timeline
points/minutes, search debounce 400 ms, queue poll interval, EID display ranges). Nothing is hard-coded.
The web app can start before the API: the connection indicator shows *Connecting* and retries (2/5/10/30 s) until the API is up.

## How Part 2 is built

- **One shared SignalR connection:** `Services/TelemetryHubService.cs` is registered *scoped* (one per Blazor circuit), so it
  lives across page navigation and is disposed with the circuit. It uses `WithAutomaticReconnect`, retries the initial connect,
  and raises `Connected` after every (re)connect so state is re-synced from REST.
- **Shared state container:** `Services/LiveStateService.cs` (scoped) holds devices, filter, selected device, feed buffer (capped at
  200), alerts, command history, insights and queue status. Pages and components only read from it, so everything survives
  navigating away and back. Updates are coalesced into one `Changed` event.
- **Components** (all in `Components/`, small and focused): `DeviceCard`/`DeviceList`, `DeviceFilterBar` (debounced search),
  `ActiveAlertList`, `CommandPanel` (commands, history, undo), `InsightsPanel` (Suggested Actions and Automated Insights),
  `TimelineChart`/`TimelinePanel` (SVG, timestamp-ordered history), `LiveFeed`, `QueueHealth`, `ConnectionStatus`, and the
  extended EID widgets `LiveEidPanel`/`EidGlyph`/`Sparkline`. Components derive from `LiveComponentBase`, which re-renders via
  `InvokeAsync(StateHasChanged)` and unsubscribes in `Dispose`.
- **Status is never colour alone:** every state has an icon and a label (`StatusBadge`), with a colour-blind-safe palette.
- Command and undo results are reflected from the hub events (`commandExecuted` / `commandUndone`), not assumed from the HTTP response.

## Demo script (everything on `/live`)

1. **Live feed and per-device status:** open `/live`. Device cards show the latest value; the feed streams readings without refreshing.
2. **Critical alert:** `curl -X POST http://localhost:5181/api/simulation/critical-alert -H "Content-Type: application/json" -d '{"kind":"PowerSpike"}'`
   (also `LowMoisture`, `OutOfRange`). The red "CRITICAL" banner appears, the device card and EID glyph distort, the alert shows once
   in the active list and the feed row is marked as priority.
3. **Priority queue health:** `POST /api/simulation/queue-pause?paused=true`, `POST /api/simulation/flood?count=50`, fire a critical
   alert, and watch the *Queue health* panel show standard vs priority depth; `queue-pause?paused=false` drains it.
4. **Disconnect once and only once:** wait for the simulator's next silent device (about 2 minutes), or stop it. After 30 s of
   silence the device shows *Disconnected* with an icon and the "sensor stopped reporting" glyph state; the active-alert list gets
   exactly one row for it. When it reports again the row disappears.
5. **Command and undo:** select an actuator (Pump A), press *Turn on*; the state flips when the `commandExecuted` event arrives and a
   history row appears. Press *Undo*: the previous state is restored. Non-actuator cards have no controls. Undo on an empty
   stack shows the API's 409 message.
6. **Search and filter:** type "pump" (debounced, one API call per pause), choose a category or alert state. Each applied filter is
   one call to `api/devices`, which the API records as a search.
7. **Suggestions:** with a low-moisture alert active in Field 1 the *Suggested Actions* panel offers "Turn on Pump A" with its
   score and reason; click it to run the command, then see it in the history. Flagged devices are highlighted in the list.
8. **Navigation keeps state:** go to *Sensor Data Ingestion and Telemetry* and back. Filter, selection, feed and history are intact
   and the connection indicator never drops (still one connection).
9. **Resilience:** stop the API; the indicator shows *Reconnecting*, restart it, and the page re-syncs by itself.

## Gaps found (not covered by the API contract; nothing was invented)

1. **Thresholds are not exposed.** The contract has no endpoint for `PowerSpikeWatts`, `LowMoisturePercent` etc., so the EID glyph
   scaling uses display ranges from the `Live` section (`PowerCriticalWatts` 500, `MoistureCriticalPercent` 20); keep them in sync with the API.
2. **No alert history.** Only the currently active set (`api/alerts/active`) and live events exist, so the UI keeps a capped session-local feed.
3. **Hub events are not replayed.** Anything that happened while the hub was disconnected is recovered by a full REST re-sync
   (devices, alerts, commands, insights) after reconnecting, not by replay.
4. **Actuator state lag.** After a command the API state changes at once (`commandExecuted`), but the simulated device only reports
   it back on its next tick (~3 s); the UI shows the API's commanded state.
5. **No "problem device" field on `DeviceStateDto`.** Devices are flagged from `alertState`/`activeAlerts` plus the `macAddress`
   of the engine's insights.
6. **`GET api/telemetry/compare`** (non-detailed) is listed in the Part 1 handover but does not exist; only `compare/detailed` is used.
7. **Queue status has no push event**, so `api/queues/status` is polled every few seconds while the live page is open.

## Notable implementation choices

- **File uploads:** Blazor's `InputFile` yields `IBrowserFile`, not the
  `IFormFile` that `CreateSensorDto` binds via `[FromForm]`. `SensorApiClient.CreateAsync`
  builds the `multipart/form-data` request by hand (including flattening the
  location chain into `Location.Name`, `Location.ParentLocation.Name`, ...
  fields) so the wire format matches what MVC model binding expects.
- **EID glyph** (`Components/EidGlyph.razor`): each metric is an axis on a
  radar polygon. A metric within its normal band sits near the dashed
  reference ring; out-of-band pulls the vertex outward/inward (visibly
  distorting the shape); a metric that's stopped reporting is pinned to the
  center and rendered hatched/grey — so "abnormal value" and "no data" are
  never visually confused. Click a card to expand the raw-value table
  (progressive disclosure).
