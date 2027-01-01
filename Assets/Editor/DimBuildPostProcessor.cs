using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class DimBuildPostProcessor : IPostprocessBuildWithReport
{
    public const string MarketingDisplayName = "Dim Time";

    public int callbackOrder => 100;

    public void OnPostprocessBuild(BuildReport report)
    {
        BuildTarget target = report.summary.platform;
        string outputPath = report.summary.outputPath;

        if (target == BuildTarget.StandaloneOSX)
        {
            string appPlist = Path.Combine(outputPath, "Contents/Info.plist");
            string xcodePlist = Path.Combine(outputPath, "Info.plist");
            if (File.Exists(appPlist))
            {
                UpdateInfoPlistDisplayName(appPlist, MarketingDisplayName);
            }
            else if (File.Exists(xcodePlist))
            {
                UpdateInfoPlistDisplayName(xcodePlist, MarketingDisplayName);
            }
        }
        else if (target == BuildTarget.iOS || target == BuildTarget.tvOS)
        {
            string infoPlist = Path.Combine(outputPath, "Info.plist");
            if (File.Exists(infoPlist))
            {
                UpdateInfoPlistDisplayName(infoPlist, MarketingDisplayName);
            }
        }
        else if (target == BuildTarget.WebGL)
        {
            string indexPath = Path.Combine(outputPath, "index.html");
            if (File.Exists(indexPath))
            {
                string html = File.ReadAllText(indexPath);
                string updated = Regex.Replace(
                    html,
                    "<title>.*?</title>",
                    $"<title>{MarketingDisplayName}</title>",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline
                );

                updated = Regex.Replace(
                    updated,
                    "(<div id=\"unity-build-title\">).*?(</div>)",
                    $"$1{MarketingDisplayName}$2",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline
                );
                if (updated != html)
                {
                    File.WriteAllText(indexPath, updated);
                    Debug.Log($"[DimBuildPostProcessor] Updated WebGL <title> to '{MarketingDisplayName}'.");
                }
            }
        }
    }

    private static void UpdateInfoPlistDisplayName(string plistPath, string displayName)
    {
        XDocument doc = XDocument.Load(plistPath);
        XElement dict = doc.Root?.Element("dict");
        if (dict == null)
        {
            Debug.LogWarning($"[DimBuildPostProcessor] Could not find <dict> in {plistPath}.");
            return;
        }

        XElement existingKey = null;
        foreach (XElement el in dict.Elements("key"))
        {
            if (el.Value == "CFBundleDisplayName")
            {
                existingKey = el;
                break;
            }
        }

        if (existingKey != null && existingKey.NextNode is XElement valEl)
        {
            valEl.Value = displayName;
        }
        else
        {
            dict.Add(new XElement("key", "CFBundleDisplayName"));
            dict.Add(new XElement("string", displayName));
        }

        doc.Save(plistPath);
        Debug.Log($"[DimBuildPostProcessor] Updated CFBundleDisplayName to '{displayName}' in {plistPath}.");
    }
}
