using System.IO;
using UnityEditor;
using UnityEngine;

public static class DimTimeIconGenerator
{
    private const int IconSize = 1024;
    private const string IconPath = "Assets/Art/DimTimeIcon_1024.png";

    [MenuItem("Dim Time/Generate 1024x1024 App Icon")]
    public static void GenerateIcon()
    {
        string dir = Path.GetDirectoryName(IconPath);
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        Texture2D tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[IconSize * IconSize];

        float center = IconSize * 0.5f;
        float radius = IconSize * 0.46f;
        float cornerRadius = IconSize * 0.22f; // Mac squircle rounding

        Color bgTop = new Color(0.08f, 0.12f, 0.28f, 1f);      // Deep Aurora twilight
        Color bgBottom = new Color(0.24f, 0.08f, 0.32f, 1f);   // Purple rift
        Color goldRim = new Color(1.0f, 0.82f, 0.24f, 1f);     // Trypillian gold
        Color tryzubBlue = new Color(0.12f, 0.52f, 0.92f, 1f); // Heroic blue
        Color hoodWhite = new Color(0.96f, 0.96f, 0.98f, 1f);  // Dim's white hood

        for (int y = 0; y < IconSize; y++)
        {
            float ny = (float)y / IconSize;
            for (int x = 0; x < IconSize; x++)
            {
                float nx = (float)x / IconSize;

                // Squircle background mask (macOS app icon style)
                float dx = Mathf.Max(0f, Mathf.Abs(x - center) - (center - cornerRadius));
                float dy = Mathf.Max(0f, Mathf.Abs(y - center) - (center - cornerRadius));
                float distToCorner = Mathf.Sqrt(dx * dx + dy * dy);

                if (distToCorner > cornerRadius)
                {
                    pixels[y * IconSize + x] = Color.clear;
                    continue;
                }

                // Smooth gradient background
                Color col = Color.Lerp(bgBottom, bgTop, ny);

                // Subtle radial light glow in upper-middle
                float glowDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.65f));
                col += new Color(0.18f, 0.32f, 0.48f) * Mathf.Max(0f, 1.0f - glowDist * 1.8f);

                // Golden Squircle Border Frame
                if (distToCorner > cornerRadius - 16f)
                {
                    col = Color.Lerp(col, goldRim, 0.85f);
                }

                // Draw Central Golden Tryzub & Sun Ring Emblem
                float emblemDx = (nx - 0.5f) * 2f;
                float emblemDy = (ny - 0.55f) * 2f;
                float emblemDist = Mathf.Sqrt(emblemDx * emblemDx + emblemDy * emblemDy);

                // Outer Sun Ring
                if (emblemDist > 0.58f && emblemDist < 0.66f)
                {
                    col = Color.Lerp(col, goldRim, 0.9f);
                }

                // Inner Hero Emblem (Dim's Hood + Tryzub Trident silhouette)
                if (emblemDist < 0.38f)
                {
                    // Trident / Hero Silhouette
                    bool isTridentCenter = Mathf.Abs(emblemDx) < 0.06f && emblemDy > -0.28f && emblemDy < 0.28f;
                    bool isTridentWingLeft = (emblemDx > -0.24f && emblemDx < -0.12f) && (emblemDy > -0.12f && emblemDy < 0.22f);
                    bool isTridentWingRight = (emblemDx > 0.12f && emblemDx < 0.24f) && (emblemDy > -0.12f && emblemDy < 0.22f);
                    bool isTridentBase = Mathf.Abs(emblemDx) < 0.22f && (emblemDy > -0.28f && emblemDy < -0.16f);

                    if (isTridentCenter || isTridentWingLeft || isTridentWingRight || isTridentBase)
                    {
                        col = Color.Lerp(col, tryzubBlue, 0.95f);
                    }
                    else
                    {
                        col = Color.Lerp(col, hoodWhite, 0.88f);
                    }
                }

                // Draw Text Banner Bar ("DIM TIME")
                if (ny > 0.14f && ny < 0.28f && nx > 0.12f && nx < 0.88f)
                {
                    col = Color.Lerp(col, goldRim, 0.92f);

                    // Text Inset Shadow
                    if (ny > 0.15f && ny < 0.27f && nx > 0.13f && nx < 0.87f)
                    {
                        col = new Color(0.12f, 0.08f, 0.20f, 1f);
                    }
                }

                pixels[y * IconSize + x] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        byte[] pngData = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        File.WriteAllBytes(IconPath, pngData);
        AssetDatabase.Refresh();

        // Assign to PlayerSettings
        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (iconTex != null)
        {
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { iconTex });
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new[] { iconTex });
            Debug.Log($"[DimTimeIconGenerator] Successfully generated and assigned 1024x1024 icon to PlayerSettings: {IconPath}");
        }
        else
        {
            Debug.LogWarning($"[DimTimeIconGenerator] Saved {IconPath} but failed to load Texture2D for PlayerSettings.");
        }
    }
}
