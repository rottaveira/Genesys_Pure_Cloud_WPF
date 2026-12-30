# GenesysWpf

WPF (.NET 10) host for Genesys Cloud Embeddable Framework using WebView2.

## Architecture

```text
WPF MainWindow
  -> WebView2
     -> https://localhost/host.html (served from Assets by a WebView2 interceptor)
        -> iframe https://apps.mypurecloud.ie/crm/index.html?...
           -> https://localhost/framework.js
              served from Assets/framework.js by the same interceptor,
              with the OAuth client ID injected at runtime
```

The local-secure development mode therefore does not need Node.js, mkcert, a localhost HTTPS server, or browser Local Network Access permission prompts.

The dedicated Genesys login window is opened as a separate WPF `PopupWindow` sharing the same WebView2 environment/profile, so cookies and authentication state are shared with the softphone.

### Code organization (MVVM)

Views contain layout and bindings only; their code-behind only sets the `DataContext` (and, for the popup, closes the window when its ViewModel requests it). There are no click/selection handlers or `x:Name` control access in the views.

```text
Views/                         MainWindow, PopupWindow (XAML + minimal code-behind)
ViewModels/                    MainWindowViewModel, DiagnosticsViewModel, PopupWindowViewModel
ViewModels/Actions/            DialInteraction, User, Association,
                               WorkitemSubscription, RawBridge
ViewModels/PlatformApi/        SessionStation, Queues, Conversation,
                               CallbackScripts, RawPlatformApi (+ aggregate)
Services/Framework/            FrameworkBridge, FrameworkEventProcessor,
                               AuthTokenService, RegionSelectionService,
                               JsonInputParser, FrameworkPayload
Services/PlatformApi/          GenesysPlatformApiClient, PlatformApiExecutor,
                               SessionStation/Queue/Conversation/CallbackScript
                               API services, JsonNodeReader
Services/WebView/              SoftphoneHostService, WebView2Configurator,
                               GenesysOptions(+Loader)
Services/Platform/             Dialog, Clipboard, UiDispatcher, ValidationReporter
Infrastructure/                ObservableObject, RelayCommand, AsyncRelayCommand,
                               CompositionRoot (manual wiring, no DI container)
Models/                        RegionOption, ApiListItem, PlatformApiResponse, ...
Behaviors/                     WebView2 registration, TextBox auto-scroll
```

Responsibilities are split by context: ViewModels own form state, validation and commands; services own transport/hosting/token lifecycle; `FrameworkEventProcessor` routes framework messages to the owning ViewModel; `PlatformApiExecutor` is the presentation boundary for API calls (result pane, logging, error dialog).

## Run

Open `GenesysWpf.sln` in Visual Studio and run the `GenesysWpf` project, or use:

```powershell
dotnet run --project .\src\GenesysWpf\GenesysWpf.csproj
```

## Configuration

Edit `src/GenesysWpf/appsettings.json`:

```json
{
  "Region": "mypurecloud.ie",
  "DeploymentMode": "LocalSecure",
  "PrivateIntegrationName": ""
}
```

The OAuth client ID is **not** committed. `Assets/framework.js` only declares
one variable with a placeholder:

```js
const GENESYS_CLIENT_ID = "__GENESYS_CLIENT_ID__";
```

and every region in `clientIds` references that variable. At runtime the WPF
host replaces the placeholder with the real value read from the git-ignored
`src/GenesysWpf/appsettings.local.json`:

```json
{
  "ClientId": "your-genesys-oauth-client-id"
}
```

Alternatively set the `GENESYS_CLIENT_ID` environment variable. Never paste
the real client ID into `framework.js` or `appsettings.json`.

### LocalSecure mode

Uses:

```text
crm=framework-local-secure
```

Genesys requests `https://localhost/framework.js`; `WebView2Configurator` intercepts `https://localhost/*` and serves `host.html`/`framework.js` from the output `Assets` folder, injecting the client ID into the script. A virtual-host folder mapping is intentionally not used, because it would serve the placeholder file directly and bypass the injection.

### Private deployment mode

For production, upload `Assets/framework.js` to a Private Genesys Cloud Embeddable Framework integration, then configure:

```json
{
  "Region": "mypurecloud.ie",
  "DeploymentMode": "Private",
  "PrivateIntegrationName": "your-integration-name"
}
```

In private mode the iframe uses the integration name as the `crm` query parameter and Genesys serves the uploaded `framework.js`. Because Genesys serves that copy, replace the `__GENESYS_CLIENT_ID__` placeholder with the real client ID in the copy you upload — but do not commit that edited copy.

## WPF controls for Embeddable Framework Actions

The right-hand WPF panel exposes every method listed in the Genesys Cloud Embeddable Framework Actions documentation:

- `addAssociation`
- `addTransferContext`
- `clickToDial` for call, SMS, and email, including queue, caller ID, utilization label, `autoPlace`, and attributes
- `subscribe` for Interaction, UserAction, Notification, and Workitem events, with optional categories
- `Interaction.addCustomAttributes`
- `Interaction.updateState`: pickup, disconnect, hold, mute, securePause, park, blindTransfer, consultTransfer, concludeTransfer, and secureSession
- `Interaction.Chat.getTranscript`
- `Interaction.Message.getTranscript`
- `Workitem.updateState`: answer, disconnect, park, and blindTransfer
- `User.getAuthToken`
- `User.setView`
- `User.updateStatus`
- `User.Notification.notifyUser`
- `User.Notification.setAudioConfiguration`

The POC also includes:

- Automatic interaction/workitem ID capture from subscription events.
- A raw bridge tab that can send any documented Action with a JSON argument object.
- Callback results and transcripts in a dedicated WPF result pane.
- `screenPop`, `processCallLog`, `openCallLog`, and `contactSearch` framework callbacks forwarded to WPF.
- A contact-search response editor for returning JSON results to Genesys.
- Auth-token handling that keeps the token only in WPF memory, never writes it to the event log, and requires an explicit copy action.

### Important limitation

These Actions control the embedded Genesys client; they do not replace every Genesys UI component. For example, station selection, queue activation, wrap-up selection, DTMF, recording/snippet controls, callback scheduling, scripts, and the interaction log editor are not exposed as Embeddable Framework Actions. The Platform API tab below covers the main gaps; anything still missing can be called through the raw Platform API explorer.

## Platform API tab

`Services/PlatformApi/GenesysPlatformApiClient.cs` calls `https://api.{region}` with the signed-in agent token obtained automatically through `User.getAuthToken`. Calls therefore run in the agent's user context, which conversation operations require. The token stays in memory and is never logged.

Implemented WPF controls:

- Session: `GET /api/v2/users/me?expand=presence,routingStatus`
- Station: `GET /api/v2/users/{userId}/station`, `GET /api/v2/stations`, associate/default/disassociate station
- Queues: `GET /api/v2/routing/queues/me`, join/unjoin with `PATCH /api/v2/users/{userId}/queues/{queueId}`
- Conversation: load participants, load/apply/get wrap-up, send DTMF, set recording state, update participant attributes
- Callback: `POST /api/v2/conversations/callbacks`, including optional scheduled time, script, caller ID, and caller ID name
- Scripts: `GET /api/v2/scripts` and use the selected script ID for callbacks
- Raw explorer: any relative Platform API path with GET/POST/PATCH/PUT/DELETE and an optional JSON body

Endpoint access still depends on the OAuth client's scopes and the signed-in user's permissions/divisions. A `403` response is shown in the result pane with the Genesys error body.

## OAuth redirect URIs

Keep the Genesys OAuth client configured for the region in use, for example:

```text
https://apps.mypurecloud.ie/crm/index.html
https://apps.mypurecloud.ie/crm/authWindow.html
```
