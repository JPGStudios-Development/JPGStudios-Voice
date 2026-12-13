using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Windows;

namespace JPGStudios.Voice;

public partial class App : Application
{
    private const string MutexName = @"Local\JPGStudios.Voice.Main";
    private const string PipeName = "JPGStudios.Voice.Callback";
    private Mutex? instanceMutex;
    private MainWindow? mainWindow;
    private CancellationTokenSource? callbackLifetime;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        instanceMutex = new Mutex(true, MutexName, out bool firstInstance);
        if (!firstInstance)
        {
            if (e.Args.Length > 0 && Uri.TryCreate(e.Args[0], UriKind.Absolute, out var callback))
                await ForwardCallbackAsync(callback.ToString());
            Shutdown();
            return;
        }

        RegisterCallbackProtocol();
        mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();

        callbackLifetime = new CancellationTokenSource();
        _ = ListenForCallbacksAsync(callbackLifetime.Token);

        if (e.Args.Length > 0 && Uri.TryCreate(e.Args[0], UriKind.Absolute, out var initialCallback))
            await mainWindow.HandleEnterpriseCallbackAsync(initialCallback.ToString());
    }

    private static void RegisterCallbackProtocol()
    {
        string executable = Environment.ProcessPath
            ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("Unable to locate JPGStudios Voice executable.");

        using var key = Registry.CurrentUser.CreateSubKey(
            @"Software\Classes\jpgstudios-voice\shell\open\command");
        key.SetValue("", $"\"{executable}\" \"%1\"");
        using var protocol = Registry.CurrentUser.CreateSubKey(
            @"Software\Classes\jpgstudios-voice");
        protocol.SetValue("", "URL:JPGStudios Voice Authentication");
        protocol.SetValue("URL Protocol", "");
    }

    private async Task ListenForCallbacksAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(
                    PipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous,
                    4096, 4096,
                    PipeAccessRuleForCurrentUser());

                await pipe.WaitForConnectionAsync(cancellationToken);
                using var reader = new StreamReader(pipe);
                string? callback = await reader.ReadLineAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(callback) &&
                    Uri.TryCreate(callback, UriKind.Absolute, out var uri) &&
                    uri.Scheme == "jpgstudios-voice" &&
                    uri.Host == "auth" &&
                    uri.AbsolutePath == "/callback" &&
                    mainWindow != null)
                {
                    await Dispatcher.InvokeAsync(
                        async () => await mainWindow.HandleEnterpriseCallbackAsync(callback));
                }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Voice callback listener: " + ex.Message);
                await Task.Delay(500, cancellationToken).ContinueWith(_ => { });
            }
        }
    }

    private static PipeSecurity PipeAccessRuleForCurrentUser()
    {
        var security = new PipeSecurity();
        var sid = WindowsIdentity.GetCurrent().User;
        if (sid != null)
            security.AddAccessRule(new PipeAccessRule(
                sid, PipeAccessRights.ReadWrite, AccessControlType.Allow));
        return security;
    }

    private static async Task ForwardCallbackAsync(string callback)
    {
        try
        {
            await using var pipe = new NamedPipeClientStream(
                ".", PipeName, PipeDirection.Out, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(3000);
            await using var writer = new StreamWriter(pipe) { AutoFlush = true };
            await writer.WriteLineAsync(callback);
        }
        catch
        {
            // A callback cannot be accepted unless the original sign-in process is running.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        callbackLifetime?.Cancel();
        callbackLifetime?.Dispose();
        instanceMutex?.ReleaseMutex();
        instanceMutex?.Dispose();
        base.OnExit(e);
    }
}