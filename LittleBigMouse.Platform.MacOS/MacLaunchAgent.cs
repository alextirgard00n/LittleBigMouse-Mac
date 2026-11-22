#nullable enable
using System;
using System.IO;
using System.Security;

namespace LittleBigMouse.Platform.MacOS;

/// <summary>
/// "Load at startup" on macOS: a per-user launch agent,
/// <c>~/Library/LaunchAgents/io.github.alextirgard00n.littlebigmouse.plist</c>, which launchd
/// runs once when the user signs in. Writing or deleting the file is the whole switch: launchd
/// reads that folder at login, so nothing is started now, and turning the option off simply
/// removes the file. macOS lists the entry under System Settings → General → Login Items &
/// Extensions ("Allow in the Background").
/// </summary>
public static class MacLaunchAgent
{
    public const string Label = "io.github.alextirgard00n.littlebigmouse";

    static string PlistPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Library", "LaunchAgents", Label + ".plist");

    /// <summary>
    /// Whether the agent exists and still points at a program that exists (an app moved or
    /// deleted since counts as not scheduled, so the switch shows the truth).
    /// </summary>
    public static bool IsScheduled()
    {
        try
        {
            if (!File.Exists(PlistPath)) return false;
            var target = TargetOf(File.ReadAllText(PlistPath));
            return target != null && (File.Exists(target) || Directory.Exists(target));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Create (or refresh) the agent so the running copy starts at login.</summary>
    public static void Schedule()
    {
        var arguments = LaunchArguments();
        if (arguments == null) return;

        Directory.CreateDirectory(Path.GetDirectoryName(PlistPath)!);
        File.WriteAllText(PlistPath, Plist(arguments));
    }

    public static void Unschedule()
    {
        try { File.Delete(PlistPath); }
        catch { /* nothing to remove */ }
    }

    /// <summary>
    /// How to start the copy that is running now. Inside an app bundle, through LaunchServices
    /// (<c>open -a</c>) so it starts as that app — the one holding the Accessibility
    /// permission. A copy run from a build folder is started directly.
    /// </summary>
    static string[]? LaunchArguments()
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe)) return null;

        const string marker = ".app/Contents/MacOS/";
        var i = exe.IndexOf(marker, StringComparison.Ordinal);
        return i >= 0
            ? ["/usr/bin/open", "-a", exe[..(i + ".app".Length)]]
            : [exe];
    }

    /// <summary>The app bundle or executable an existing agent launches.</summary>
    static string? TargetOf(string plist)
    {
        // The last <string> of ProgramArguments is the target in both forms written above.
        var start = plist.IndexOf("<key>ProgramArguments</key>", StringComparison.Ordinal);
        if (start < 0) return null;
        var end = plist.IndexOf("</array>", start, StringComparison.Ordinal);
        if (end < 0) return null;
        var last = plist.LastIndexOf("<string>", end, end - start, StringComparison.Ordinal);
        if (last < 0) return null;
        var valueStart = last + "<string>".Length;
        var valueEnd = plist.IndexOf("</string>", valueStart, StringComparison.Ordinal);
        if (valueEnd < 0) return null;
        return System.Net.WebUtility.HtmlDecode(plist[valueStart..valueEnd]);
    }

    static string Plist(string[] arguments)
    {
        var args = string.Concat(Array.ConvertAll(arguments,
            a => $"\n        <string>{SecurityElement.Escape(a)}</string>"));
        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
                <key>Label</key>
                <string>{Label}</string>
                <key>ProgramArguments</key>
                <array>{args}
                </array>
                <key>RunAtLoad</key>
                <true/>
                <key>LimitLoadToSessionType</key>
                <string>Aqua</string>
                <key>ProcessType</key>
                <string>Interactive</string>
            </dict>
            </plist>

            """;
    }
}
