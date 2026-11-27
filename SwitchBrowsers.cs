using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Switch Browsers")]
[assembly: AssemblyProduct("Switch Browsers")]

internal static class SwitchBrowsers
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [STAThread]
    private static int Main(string[] args)
    {
        var source = ForegroundProcess();
        if (args.Length != 1 || !IsWebUrl(args[0]))
        {
            MessageBox.Show("Pass one HTTP or HTTPS URL to Switch Browsers.", "Switch Browsers");
            return 1;
        }

        string browser = null;
        try
        {
            var folder = AppDomain.CurrentDomain.BaseDirectory;
            var url = new Uri(args[0]);
            var config = BrowserConfiguration.Read(Path.Combine(folder, "switch-browsers.json"));
            browser = config == null
                ? BrowserFor(source, url, ReadHostRules(Path.Combine(folder, "browser-rules.txt")))
                : config.SelectBrowser(url);
            var definition = config == null ? null : config.Browsers[browser];
            var path = definition == null ? FindBrowser(browser) : definition.Executable;
            if (path == null)
                throw new FileNotFoundException(browser + " was not found.");

            if (string.Equals(Path.GetFullPath(path), Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Switch Browsers cannot use itself as a browser.");

            using (Process.Start(new ProcessStartInfo
            {
                FileName = path,
                Arguments = BuildArguments(definition == null ? null : definition.Arguments, args[0]),
                UseShellExecute = false
            })) { }

            WriteDiagnostic(source, browser, "launched");
            return 0;
        }
        catch (Exception error)
        {
            WriteDiagnostic(source, browser ?? "(none)", "failed");
            MessageBox.Show(error.Message, "Switch Browsers", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    internal static bool IsWebUrl(string value)
    {
        Uri uri;
        return !string.IsNullOrEmpty(value) && !value.Contains("\"")
            && !value.Any(char.IsWhiteSpace) && !value.Any(char.IsControl)
            && Uri.TryCreate(value, UriKind.Absolute, out uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && uri.Host.Length > 0;
    }

    internal static string BuildArguments(string[] arguments, string url)
    {
        return string.Join(" ", (arguments ?? new string[0]).Concat(new[] { url }).Select(QuoteArgument));
    }

    private static string QuoteArgument(string value)
    {
        // Double backslashes immediately before a literal quote or the closing quote.
        return "\"" + Regex.Replace(value, @"(\\*)""|(\\+)$", match =>
            match.Groups[1].Success
                ? match.Groups[1].Value + match.Groups[1].Value + "\\\""
                : match.Value + match.Value) + "\"";
    }

    internal static Dictionary<string, string> ReadHostRules(string path)
    {
        var rules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string[] lines;
        try { lines = File.ReadAllLines(path); }
        catch (FileNotFoundException) { return rules; }

        for (int index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                continue;

            var parts = line.Split('=');
            var browser = parts[0].Trim().ToLowerInvariant();
            var host = parts.Length == 2 ? NormalizeRuleHost(parts[1].Trim()) : null;
            var location = Path.GetFileName(path) + ":" + (index + 1) + ": ";
            if (host == null || (browser != "edge" && browser != "chrome"))
                throw new FormatException(location + "Expected edge = example.com or chrome = example.com.");

            var executable = browser == "edge" ? "msedge.exe" : "chrome.exe";
            string previous;
            if (rules.TryGetValue(host, out previous) && previous != executable)
                throw new FormatException(location + "Hostname is assigned to both browsers: " + host);

            rules[host] = executable;
        }

        return rules;
    }

    private static string NormalizeRuleHost(string host)
    {
        if (host.EndsWith(".", StringComparison.Ordinal))
            host = host.Substring(0, host.Length - 1);

        try { host = new IdnMapping { UseStd3AsciiRules = true }.GetAscii(host); }
        catch (ArgumentException) { return null; }

        return host.Contains(".") && Uri.CheckHostName(host) == UriHostNameType.Dns
            ? host.TrimEnd('.')
            : null;
    }

    internal static string BrowserFor(string source, Uri url, IDictionary<string, string> rules)
    {
        string browser;
        if (url.HostNameType == UriHostNameType.Dns && rules.TryGetValue(url.IdnHost.TrimEnd('.'), out browser))
            return browser;

        return string.Equals(source, "ChatGPT", StringComparison.OrdinalIgnoreCase)
            || string.Equals(source, "Codex", StringComparison.OrdinalIgnoreCase)
            ? "msedge.exe"
            : "chrome.exe";
    }

    private static string ForegroundProcess()
    {
        uint processId;
        GetWindowThreadProcessId(GetForegroundWindow(), out processId);
        if (processId == 0)
            return null;

        try
        {
            using (var process = Process.GetProcessById((int)processId))
                return process.ProcessName;
        }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (System.ComponentModel.Win32Exception) { return null; }
    }

    private static string FindBrowser(string browser)
    {
        const string appPaths = @"Software\Microsoft\Windows\CurrentVersion\App Paths\";
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using (var key = hive.OpenSubKey(appPaths + browser))
            {
                var path = key == null ? null : key.GetValue("") as string;
                if (path != null && File.Exists(path.Trim('"')))
                    return path.Trim('"');
            }
        }

        var subfolder = browser == "msedge.exe" ? @"Microsoft\Edge\Application" : @"Google\Chrome\Application";
        foreach (var root in new[] { "ProgramW6432", "ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA" })
        {
            var folder = Environment.GetEnvironmentVariable(root);
            if (!string.IsNullOrEmpty(folder))
            {
                var path = Path.Combine(folder, subfolder, browser);
                if (File.Exists(path))
                    return path;
            }
        }

        return null;
    }

    private static void WriteDiagnostic(string source, string browser, string status)
    {
        string folder = AppDomain.CurrentDomain.BaseDirectory;
        if (!File.Exists(Path.Combine(folder, "diagnostics.on")))
            return;

        try
        {
            File.AppendAllText(Path.Combine(folder, "diagnostics.log"),
                string.Format("{0:O}\t{1}\t{2}\t{3}{4}", DateTimeOffset.Now,
                    source ?? "(unknown)", browser, status, Environment.NewLine));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}


