# GenesysWpf

WPF (.NET 10) host for Genesys Cloud Embeddable Framework using WebView2.

## Architecture

```text
WPF MainWindow
  -> WebView2
     -> https://localhost/host.html (Assets folder mapped to localhost)
        -> iframe https://apps.mypurecloud.ie/crm/index.html?...
           -> https://localhost/framework.js
              intercepted by WebView2 and served from Assets/framework.js
```

The local-secure development mode therefore does not need Node.js, mkcert, a localhost HTTPS server, or browser Local Network Access permission prompts.

The dedicated Genesys login window is opened as a separate WPF `PopupWindow` sharing the same WebView2 environment/profile, so cookies and authentication state are shared with the softphone.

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

### LocalSecure mode

Uses:

```text
crm=framework-local-secure
```

Genesys requests `https://localhost/framework.js`; `WebView2Configurator` intercepts that request and returns `Assets/framework.js` with the required CORS headers.

### Private deployment mode

For production, upload `Assets/framework.js` to a Private Genesys Cloud Embeddable Framework integration, then configure:

```json
{
  "Region": "mypurecloud.ie",
  "DeploymentMode": "Private",
  "PrivateIntegrationName": "your-integration-name"
}
```

In private mode the iframe uses the integration name as the `crm` query parameter and Genesys serves the uploaded `framework.js`.

## Included bridge examples

- Click-to-dial from WPF to Embeddable Framework.
- User status update from WPF.
- Framework events (`screenPop`, `processCallLog`, subscriptions, etc.) forwarded from `framework.js` to the WPF event log.
- Camera, microphone, and notification permissions granted in WebView2.
- Popup/login windows handled with `NewWindowRequested`.

## OAuth redirect URIs

Keep the Genesys OAuth client configured for the region in use, for example:

```text
https://apps.mypurecloud.ie/crm/index.html
https://apps.mypurecloud.ie/crm/authWindow.html
```
