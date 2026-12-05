# JPGStudios Voice

Native Windows communications application by JPGStudios Productions LLC.

Open JPGStudios.Voice.csproj in Visual Studio with the .NET desktop development workload and .NET 10 SDK. Press F5 to run. This alpha is an offline interface preview; live calls, SMS and authentication are not implemented.

Publish: `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish`
