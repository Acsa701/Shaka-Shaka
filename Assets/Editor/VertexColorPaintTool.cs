using UnityEditor;
using UnityEngine;

[ExecuteInEditMode]
public class VertexColorPaintTool : EditorWindow
{
    public Mesh targetMesh;
    public Color paintColor = Color.white;
    [Range(0, 1)] public float brushRadius = 0.5f;
    [Range(0, 1)] public float paintStrength = 1.0f;
    
    private Mesh workingMesh;
    private Color[] colors;
    private Vector3[] vertices;
    private bool isPainting;

    [MenuItem("Window/Vertex Color Paint Tool")]
    public static void ShowWindow()
    {
        GetWindow<VertexColorPaintTool>("Vertex Color Paint");
    }

    void OnGUI()
    {
        GUILayout.Label("Vertex Color Paint Tool", EditorStyles.boldLabel);
        GUILayout.Label("Useful for modulating muscle strength via vertex color R channel.", EditorStyles.wordWrappedLabel);
        
        targetMesh = EditorGUILayout.ObjectField("Target Mesh", targetMesh, typeof(Mesh), false) as Mesh;
        paintColor = EditorGUILayout.ColorField("Paint Color", paintColor);
        brushRadius = EditorGUILayout.Slider("Brush Radius", brushRadius, 0.01f, 5f);
        paintStrength = EditorGUILayout.Slider("Paint Strength", paintStrength, 0.1f, 1.0f);

        GUILayout.Space(10);
        GUILayout.Label("Instructions:", EditorStyles.boldLabel);
        GUILayout.Label("1. Select a mesh with a Skinned Mesh Renderer in the Scene.");
        GUILayout.Label("2. Assign it to 'Target Mesh' above.");
        GUILayout.Label("3. In the Scene view, hold Ctrl + Mouse to paint.");
        GUILayout.Label("4. Painting writes to the R channel of vertex colors.");
        GUILayout.Label("5. Click 'Save to Asset' to save the mesh asset.");

        GUILayout.Space(10);
        if (GUILayout.Button("Clear All Vertex Colors", GUILayout.Height(30)))
        {
            ClearColors();
        }

        if (GUILayout.Button("Save to Asset", GUILayout.Height(30)))
        {
            SaveMesh();
        }
    }

    void OnSceneGUI(SceneView sceneView)
    {
        if (targetMesh == null) return;

        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        
        // detect Ctrl+click to paint
        Event e = Event.current;
        if (e.type == EventType.MouseDown && e.control)
        {
            isPainting = true;
            e.Use();
        }
        if (e.type == EventType.MouseUp && isPainting)
        {
            isPainting = false;
            e.Use();
        }

        if (isPainting && e.type == EventType.MouseMove)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            PaintAtRaycast(ray);
            e.Use();
        }
    }

    void PaintAtRaycast(Ray ray)
    {
        if (workingMesh == null)
        {
            workingMesh = Instantiate(targetMesh);
            vertices = workingMesh.vertices;
            colors = workingMesh.colors;
            if (colors == null || colors.Length == 0)
            {
                colors = new Color[vertices.Length];
                for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            }
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertPos = vertices[i];
            float dist = Vector3.Distance(ray.origin + ray.direction * 10, vertPos);
            if (dist < brushRadius)
            {
                float falloff = 1.0f - (dist / brushRadius);
                colors[i].r = Mathf.Clamp01(colors[i].r + falloff * paintStrength);
                colors[i].g = colors[i].r; // keep RGB synced for consistency
                colors[i].b = colors[i].r;
            }
        }

        workingMesh.colors = colors;
        targetMesh.colors = colors;
    }

    void ClearColors()
    {
        if (targetMesh == null) return;
        var cols = new Color[targetMesh.vertexCount];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        targetMesh.colors = cols;
        EditorUtility.DisplayDialog("Cleared", "All vertex colors reset to white.", "OK");
    }

    void SaveMesh()
    {
        if (targetMesh == null)
        {
            EditorUtility.DisplayDialog("Error", "No mesh assigned.", "OK");
            return;
        }
        
        string path = EditorUtility.SaveFilePanel("Save Mesh with Vertex Colors", "Assets", targetMesh.name, "asset");
        if (string.IsNullOrEmpty(path)) return;

        path = path.Replace(Application.dataPath, "Assets");
        Mesh savedMesh = Instantiate(targetMesh);
        if (colors != null && colors.Length > 0)
            savedMesh.colors = colors;
        
        AssetDatabase.CreateAsset(savedMesh, path);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Saved", $"Mesh saved to {path}", "OK");
    }
}
