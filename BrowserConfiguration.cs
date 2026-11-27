using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

[DataContract]
internal sealed class BrowserConfiguration
{
    [DataMember(Name = "browsers", IsRequired = true)]
    public Dictionary<string, BrowserDefinition> Browsers { get; set; }

    [DataMember(Name = "rules", IsRequired = true)]
    public UrlRule[] Rules { get; set; }

    [DataMember(Name = "defaultBrowser", IsRequired = true)]
    public string DefaultBrowser { get; set; }

    internal static BrowserConfiguration Read(string path)
    {
        string json;
        try { json = File.ReadAllText(path, Encoding.UTF8); }
        catch (FileNotFoundException) { return null; }

        try
        {
            var serializer = new DataContractJsonSerializer(typeof(BrowserConfiguration),
                new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var config = (BrowserConfiguration)serializer.ReadObject(stream);
                if (config == null)
                    throw new FormatException("Expected a JSON configuration object.");
                config.Validate();
                return config;
            }
        }
        catch (SerializationException error)
        {
            throw new FormatException(Path.GetFileName(path) + ": " + error.Message, error);
        }
        catch (FormatException error)
        {
            throw new FormatException(Path.GetFileName(path) + ": " + error.Message, error);
        }
    }

    private void Validate()
    {
        if (Browsers == null || string.IsNullOrWhiteSpace(DefaultBrowser) || !Browsers.ContainsKey(DefaultBrowser))
            throw new FormatException("defaultBrowser must name a browser in browsers.");
        if (Rules == null)
            throw new FormatException("rules must be an array.");

        foreach (var entry in Browsers)
        {
            var browser = entry.Value;
            var executable = browser == null ? null : browser.Executable;
            if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(executable)
                || !Regex.IsMatch(executable, @"^(?:[a-zA-Z]:[\\/]|\\\\[^\\/]+\\[^\\/]+\\)")
                || !executable.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                || executable.Any(char.IsControl) || executable.Contains("\""))
                throw new FormatException("browsers." + entry.Key + ".executable must be an absolute .exe path.");
            if (browser.Arguments != null && browser.Arguments.Any(argument => argument == null || argument.Any(char.IsControl)))
                throw new FormatException("browsers." + entry.Key + ".arguments must contain valid argument strings.");
        }

        for (int index = 0; index < Rules.Length; index++)
        {
            var rule = Rules[index];
            var location = "rules[" + index + "]";
            if (rule == null || string.IsNullOrWhiteSpace(rule.Url) || !SwitchBrowsers.IsWebUrl(rule.Url))
                throw new FormatException(location + ".url must be an absolute HTTP or HTTPS URL.");
            if (rule.Match != "exact" && rule.Match != "prefix")
                throw new FormatException(location + ".match must be exact or prefix.");
            if (string.IsNullOrWhiteSpace(rule.Browser) || !Browsers.ContainsKey(rule.Browser))
                throw new FormatException(location + ".browser must name a browser in browsers.");

            rule.ParsedUrl = new Uri(rule.Url);
        }
    }

    internal string SelectBrowser(Uri url)
    {
        foreach (var rule in Rules)
        {
            if (rule.Matches(url))
                return rule.Browser;
        }

        return DefaultBrowser;
    }
}

[DataContract]
internal sealed class BrowserDefinition
{
    [DataMember(Name = "executable", IsRequired = true)]
    public string Executable { get; set; }

    [DataMember(Name = "arguments")]
    public string[] Arguments { get; set; }
}

[DataContract]
internal sealed class UrlRule
{
    [DataMember(Name = "url", IsRequired = true)]
    public string Url { get; set; }

    [DataMember(Name = "match", IsRequired = true)]
    public string Match { get; set; }

    [DataMember(Name = "browser", IsRequired = true)]
    public string Browser { get; set; }

    internal Uri ParsedUrl { get; set; }

    internal bool Matches(Uri url)
    {
        if (ParsedUrl.Scheme != url.Scheme || ParsedUrl.Port != url.Port
            || !string.Equals(ParsedUrl.IdnHost.TrimEnd('.'), url.IdnHost.TrimEnd('.'), StringComparison.OrdinalIgnoreCase))
            return false;

        if (Match == "exact")
            return url.AbsolutePath == ParsedUrl.AbsolutePath;

        var prefix = ParsedUrl.AbsolutePath;
        if (prefix.EndsWith("//", StringComparison.Ordinal))
            return url.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal);

        prefix = prefix.TrimEnd('/');
        return url.AbsolutePath == prefix || url.AbsolutePath.StartsWith(prefix + "/", StringComparison.Ordinal);
    }
}

