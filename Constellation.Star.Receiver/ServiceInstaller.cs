// Constellation - IntelliStar data aggregation and affiliate management system
// Copyright (C) 2026 sudokoko/nekosrc. Licensed under AGPL-3.0.
// 
// Brought to you by the OwO Telecom Crew™. OGs of the TWC in the IND/BLI.
// 
// First came Azmo. Then there was Brick, and lo, it was Biatch. And now... Aria. The
// old texts spoke of a fourth, one whose name would fall soft as a hymn, and I spent
// years bracing for her. Nobody warned me she would be the one worth staying for.
// 
// inquiries@theweather.company

using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.ServiceProcess;
using Microsoft.Win32;

namespace Constellation.Star.Receiver;

/// <summary>
///     Installs and controls the Windows service and its loopback network adapter.
/// </summary>
[SupportedOSPlatform("windows")]
internal static partial class ServiceInstaller
{
    private const string Display = "Constellation Star Receiver";
    private const string Loopback = "TS_Loopback";
    private const string LoopbackDescription = "Loopback Adapter";
    private const string Name = "ConstellationStarReceiver";
    private const string NetClass = "{4d36e972-e325-11ce-bfc1-08002be10318}";

    private static readonly (string Name, string Label, Action? Run)[] Actions =
    [
        ("install", "Install / Update", Install),
        ("uninstall", "Uninstall", Uninstall),
        ("start", "Start", () => Control(true)),
        ("stop", "Stop", () => Control(false)),
        ("restart", "Restart", () =>
        {
            Control(false);
            Control(true);
        }),
        ("status", "Status", null),
    ];

    private static readonly Guid NetClassGuid = new(NetClass);

    /// <summary>
    ///     Runs a service action from the command line, or a menu when started without arguments.
    /// </summary>
    /// <param name="args">The command line arguments. The first one names the action.</param>
    /// <param name="code">The process exit code, or 0 when nothing was handled.</param>
    /// <returns>
    ///     <see langword="true" /> when the process should exit, or <see langword="false" /> to run the receiver.
    /// </returns>
    /// <remarks>
    ///     The menu only opens when no other process shares the console. Actions restart elevated when needed.
    /// </remarks>
    public static bool TryRun(string[] args, out int code)
    {
        int action = args.Length > 0
            ? Array.FindIndex(Actions, a => a.Name.Equals(args[0], StringComparison.OrdinalIgnoreCase))
            : -1;
        code = 0;
        if (action < 0 && (args.Length > 0 || GetConsoleProcessList(out _, 1) != 1)) return false;

        code = !Environment.IsPrivilegedProcess
            ? Elevate(action < 0
                ? ""
                : $"{Actions[action].Name} --pause")
            : action < 0
                ? Menu()
                : RunOnce(Actions[action].Run, args.Contains("--pause"));
        return true;
    }

    private static NetworkInterface? Adapter() => NetworkInterface.GetAllNetworkInterfaces()
        .FirstOrDefault(n => n.Name.Equals(Loopback, StringComparison.OrdinalIgnoreCase));

    private static void CallClassInstaller(int function, DeviceSelector select)
    {
        DeviceInfoData data = new()
        {
            Size = Marshal.SizeOf<DeviceInfoData>(),
        };
        IntPtr set = SetupDiCreateDeviceInfoList(NetClassGuid, IntPtr.Zero);
        try
        {
            if (!select(set, ref data) || !SetupDiCallClassInstaller(function, set, ref data)) throw new Win32Exception();
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
    }

    private static void Control(bool start)
    {
        using ServiceController service = new(Name);
        ServiceControllerStatus target = start
            ? ServiceControllerStatus.Running
            : ServiceControllerStatus.Stopped;
        if (service.Status == target) return;

        if (start) service.Start();
        else service.Stop();
        service.WaitForStatus(target, TimeSpan.FromMinutes(1));
    }

    private static int Elevate(string arguments)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!, arguments)
                {
                    UseShellExecute = true,
                    Verb            = "runas",
                })
                ?.Dispose();
            return 0;
        }
        catch (Win32Exception)
        {
            return 1;
        }
    }

    private static void Install()
    {
        string exe = Environment.ProcessPath!;
        if (!Path.GetFileNameWithoutExtension(exe)
                .Equals(Assembly.GetEntryAssembly()?.GetName().Name, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Install from the published Constellation.Star.Receiver.exe.");

        InstallLoopback();
        bool exists = Status() is not null;
        if (exists) Control(false);
        Run("sc.exe",
            $"""{(exists ? "config" : "create")} {Name} binPath= "\"{exe}\"" DisplayName= "{Display}" start= delayed-auto""");
        Run("sc.exe", $"""description {Name} "Receives video feeds and SCMT commands for this Star." """);
        Run("sc.exe", $"failure {Name} reset= 86400 actions= restart/5000/restart/5000/restart/30000");
        Control(true);
    }

    private static void InstallLoopback()
    {
        if (Adapter() is null)
        {
            HashSet<string> existing = [.. NetworkInterface.GetAllNetworkInterfaces().Select(n => n.Id)];
            CallClassInstaller(0x19, static (set, ref data) =>
                SetupDiCreateDeviceInfo(set, "NET", NetClassGuid, null, IntPtr.Zero, 1, ref data) &&
                SetupDiSetDeviceRegistryProperty(set, ref data, 1, "*MSLOOP\0", 18));
            string inf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "inf", "netloop.inf");
            if (!UpdateDriverForPlugAndPlayDevices(IntPtr.Zero, "*MSLOOP", inf, 1, out _)) throw new Win32Exception();

            NetworkInterface? adapter = null;
            for (int i = 0; adapter is null && i < 30; i++)
            {
                Thread.Sleep(500);
                adapter = NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(n => n.Description.Contains(LoopbackDescription) && !existing.Contains(n.Id));
            }

            if (adapter is null) throw new InvalidOperationException("The loopback adapter was installed but never appeared.");

            Run("netsh", $"""interface set interface name="{adapter.Name}" newname="{Loopback}" """);
        }

        Run("netsh", $"""interface ipv4 set address name="{Loopback}" source=static address=172.24.0.1 mask=255.255.255.0""");
    }

    private static int Invoke(Action? action)
    {
        try
        {
            action?.Invoke();
            return 0;
        }
        catch (Exception exception)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($" {exception.Message}");
            Console.ResetColor();
            return 1;
        }
    }

    private static int Menu()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine($" {Display}\n");
            ShowStatus();
            Console.WriteLine();
            for (int i = 0; i < 5; i++) Console.WriteLine($" {i + 1}. {Actions[i].Label}");
            Console.Write(" 6. Exit\n\n Select an option: ");

            char key;
            do
            {
                key = Console.ReadKey(true).KeyChar;
            }
            while (key is < '1' or > '6');
            Console.WriteLine($"{key}\n");
            if (key == '6') return 0;

            Invoke(Actions[key - '1'].Run);
            Console.WriteLine();
            Pause();
        }
    }

    private static void Pause()
    {
        Console.Write("Press any key to continue . . . ");
        Console.ReadKey(true);
        Console.WriteLine();
    }

    private static void Run(string file, string arguments)
    {
        using Process process = Process.Start(new ProcessStartInfo(file, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
        })!;
        string output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException(string.Join(' ',
                output.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)));
    }

    private static int RunOnce(Action? action, bool pause)
    {
        int code = Invoke(action);
        ShowStatus();
        if (pause) Pause();
        return code;
    }

    private static void ShowStatus()
    {
        string addresses = string.Join(", ", Adapter()
                                                 ?.GetIPProperties()
                                                 .UnicastAddresses
                                                 .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                                                 .Select(a => a.Address) ??
                                             []);
        Console.WriteLine($" Service: {Status()?.ToString().ToUpperInvariant() ?? "NOT INSTALLED"}");
        Console.WriteLine($" Loopback: {(addresses.Length > 0 ? $"{Loopback} ({addresses})" : "NOT INSTALLED")}");
    }

    private static ServiceControllerStatus? Status()
    {
        ServiceController[] services = ServiceController.GetServices();
        try
        {
            return services.FirstOrDefault(s => s.ServiceName.Equals(Name, StringComparison.OrdinalIgnoreCase))?.Status;
        }
        finally
        {
            foreach (ServiceController service in services) service.Dispose();
        }
    }

    private static void Uninstall()
    {
        if (Status() is not null)
        {
            Control(false);
            Run("sc.exe", $"delete {Name}");
        }

        if (Adapter() is not { } adapter || !adapter.Description.Contains(LoopbackDescription)) return;

        string instance =
            Registry.GetValue($@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Network\{NetClass}\{adapter.Id}\Connection",
                "PnPInstanceId", null) as string ??
            throw new InvalidOperationException($"Could not find the device for {Loopback}.");
        CallClassInstaller(0x05,
            (set, ref data) => SetupDiOpenDeviceInfo(set, instance, IntPtr.Zero, 0, ref data));
    }

    [LibraryImport("kernel32.dll")]
    private static partial uint GetConsoleProcessList(out uint list, uint count);

    [LibraryImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiCallClassInstaller(int function, IntPtr set, ref DeviceInfoData data);

    [LibraryImport("setupapi.dll", EntryPoint = "SetupDiCreateDeviceInfoW", SetLastError = true,
        StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiCreateDeviceInfo
    (
        IntPtr set,
        string name,
        in Guid classGuid,
        string? description,
        IntPtr hwndParent,
        int flags,
        ref DeviceInfoData data
    );

    [LibraryImport("setupapi.dll", SetLastError = true)]
    private static partial IntPtr SetupDiCreateDeviceInfoList(in Guid classGuid, IntPtr hwndParent);

    [LibraryImport("setupapi.dll")]
    private static partial void SetupDiDestroyDeviceInfoList(IntPtr set);

    [LibraryImport("setupapi.dll", EntryPoint = "SetupDiOpenDeviceInfoW", SetLastError = true,
        StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiOpenDeviceInfo
        (IntPtr set, string instanceId, IntPtr hwndParent, int flags, ref DeviceInfoData data);

    [LibraryImport("setupapi.dll", EntryPoint = "SetupDiSetDeviceRegistryPropertyW", SetLastError = true,
        StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetupDiSetDeviceRegistryProperty
        (IntPtr set, ref DeviceInfoData data, int property, string buffer, int size);

    [LibraryImport("newdev.dll", EntryPoint = "UpdateDriverForPlugAndPlayDevicesW", SetLastError = true,
        StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UpdateDriverForPlugAndPlayDevices
        (IntPtr hwndParent, string hardwareId, string infPath, int flags, [MarshalAs(UnmanagedType.Bool)] out bool reboot);

    private delegate bool DeviceSelector(IntPtr set, ref DeviceInfoData data);

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceInfoData
    {
        public int Size;
        public Guid ClassGuid;
        public int DevInst;
        public IntPtr Reserved;
    }
}
