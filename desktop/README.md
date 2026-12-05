# JPGStudios Voice — Native Windows Desktop
Developed by JPGStudios Productions LLC.

Requires Windows and the .NET 10 SDK. From the repository root:

```powershell
dotnet run --project desktop/JPGStudios.Voice.csproj
```

Publish a self-contained Windows x64 executable:

```powershell
dotnet publish desktop/JPGStudios.Voice.csproj -c Release -r win-x64 --self-contained true
```

This is an offline interface preview. Live SIP, SMS, login and installer are not implemented. The earlier Electron prototype remains in the repository for reference; it is not required for this native application.
