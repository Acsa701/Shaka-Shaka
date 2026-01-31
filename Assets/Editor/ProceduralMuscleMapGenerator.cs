using UnityEditor;
using UnityEngine;
using System.IO;

// Simple procedural muscle definition map generator
// Outputs a Texture2D with R = concave (valleys), G = convex (peaks)
[MenuItem("Tools/Procedural Muscle Map Generator")]
public class ProceduralMuscleMapGenerator : EditorWindow
{
    int width = 2048;
    int height = 2048;
    float globalStrength = 1.0f;
    float contrast = 1.2f;
    int blurIterations = 2;
    string savePath = "Assets/ProceduralMuscleMap.png";

    Texture2D previewTex;

    [MenuItem("Window/Procedural Muscle Map Generator")]
    public static void ShowWindow()
    {
        var w = GetWindow<ProceduralMuscleMapGenerator>("Muscle Map Generator");
        w.minSize = new Vector2(400, 300);
    }

    void OnGUI()
    {
        GUILayout.Label("Procedural Muscle Definition Map", EditorStyles.boldLabel);
        width = EditorGUILayout.IntField("Width", width);
        height = EditorGUILayout.IntField("Height", height);
        globalStrength = EditorGUILayout.Slider("Global Strength", globalStrength, 0f, 3f);
        contrast = EditorGUILayout.Slider("Contrast", contrast, 0.2f, 3f);
        blurIterations = EditorGUILayout.IntSlider("Blur Iterations", blurIterations, 0, 8);
        savePath = EditorGUILayout.TextField("Save Path", savePath);

        if (GUILayout.Button("Generate Preview"))
        {
            GeneratePreview();
        }

        if (previewTex != null)
        {
            GUILayout.Label("Preview (R = Concave, G = Convex)");
            Rect r = GUILayoutUtility.GetRect(256, 256, GUILayout.ExpandWidth(false));
            EditorGUI.DrawPreviewTexture(r, previewTex);
        }

        GUILayout.Space(8);
        if (GUILayout.Button("Generate & Save Texture"))
        {
            var tex = GenerateTexture(width, height);
            var bytes = tex.EncodeToPNG();
            File.WriteAllBytes(savePath, bytes);
            AssetDatabase.ImportAsset(savePath);
            TextureImporter ti = AssetImporter.GetAtPath(savePath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false; // keep linear for mask use
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            EditorUtility.DisplayDialog("Saved", "Muscle map saved to: " + savePath, "OK");
        }
    }

    void GeneratePreview()
    {
        previewTex = GenerateTexture(width, height);
    }

    Texture2D GenerateTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float[,] heightMap = new float[w, h];

        // default muscle centers (normalized UV coordinates) with radius and strength
        var muscles = new Muscle[] {
            // chest (two pectoral humps)
            new Muscle(new Vector2(0.38f,0.62f), 0.22f, 1.0f),
            new Muscle(new Vector2(0.62f,0.62f), 0.22f, 1.0f),
            // deltoids
            new Muscle(new Vector2(0.22f,0.68f), 0.12f, 0.6f),
            new Muscle(new Vector2(0.78f,0.68f), 0.12f, 0.6f),
            // biceps (left/right)
            new Muscle(new Vector2(0.2f,0.5f), 0.11f, 0.6f),
            new Muscle(new Vector2(0.8f,0.5f), 0.11f, 0.6f),
            // abs (series)
            new Muscle(new Vector2(0.5f,0.44f), 0.12f, 0.9f),
            new Muscle(new Vector2(0.5f,0.36f), 0.10f, 0.7f),
            new Muscle(new Vector2(0.5f,0.28f), 0.09f, 0.5f),
            // obliques
            new Muscle(new Vector2(0.32f,0.48f), 0.09f, 0.45f),
            new Muscle(new Vector2(0.68f,0.48f), 0.09f, 0.45f),
        };

        // accumulate bumps
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;
                float ny = (y + 0.5f) / h;
                float val = 0f;
                foreach (var m in muscles)
                {
                    float dx = (nx - m.center.x) / m.radius;
                    float dy = (ny - m.center.y) / m.radius;
                    float d2 = dx * dx + dy * dy;
                    float bump = Mathf.Exp(-d2 * 2.0f); // gaussian-ish
                    val += bump * m.strength;
                }
                heightMap[x, y] = val * globalStrength;
            }
        }

        // normalize
        float min = float.MaxValue, max = float.MinValue;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = heightMap[x,y]; if (v < min) min = v; if (v > max) max = v; }
        float range = Mathf.Max(1e-6f, max - min);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float v = (heightMap[x, y] - min) / range; // 0..1
                // apply contrast
                v = Mathf.Pow(v, 1.0f / Mathf.Max(0.01f, contrast));
                heightMap[x, y] = Mathf.Clamp01(v);
            }
        }

        // optional blur
        for (int i = 0; i < blurIterations; i++) { Blur(heightMap, w, h); }

        // generate RG channels: R = concave (valleys), G = convex (peaks)
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float v = heightMap[x, y];
                float convex = Mathf.SmoothStep(0.45f, 1.0f, v);
                float concave = Mathf.SmoothStep(0.55f, 0.0f, v); // inverted
                Color col = new Color(concave, convex, 0f, 1f);
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return tex;
    }

    void Blur(float[,] map, int w, int h)
    {
        float[,] tmp = new float[w, h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float acc = 0f; int count = 0;
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int nx = Mathf.Clamp(x + ox, 0, w - 1);
                    int ny = Mathf.Clamp(y + oy, 0, h - 1);
                    acc += map[nx, ny]; count++;
                }
                tmp[x, y] = acc / count;
            }
        }
        System.Array.Copy(tmp, map, w * h);
    }

    struct Muscle { public Vector2 center; public float radius; public float strength; public Muscle(Vector2 c, float r, float s) { center = c; radius = r; strength = s; } }
}
