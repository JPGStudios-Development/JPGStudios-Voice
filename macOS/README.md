# JPGStudios Voice — macOS development preview

This is a separate Avalonia desktop project targeting .NET 10. The Windows WPF application on main is unchanged.

On macOS with the .NET 10 SDK installed:
```sh
dotnet restore macOS/JPGStudios.Voice.Mac.csproj
dotnet run --project macOS/JPGStudios.Voice.Mac.csproj
```

This initial scaffold includes navigation and an interactive dial pad. It does not yet authenticate employees, register SIP, make calls, or access audio. Do not use it as a production softphone. Next steps: extract shared authentication and SIP services, implement Keychain credential storage, port call history and audio using a macOS-compatible media backend, test on Apple Silicon and Intel, and package/sign the app.
