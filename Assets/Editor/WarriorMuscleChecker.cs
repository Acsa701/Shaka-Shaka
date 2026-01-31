using UnityEngine;
using UnityEditor;
using System.Text;

public class WarriorMuscleChecker : EditorWindow
{
    Vector2 scroll;
    [MenuItem("Tools/Warrior Muscle/Checker")]
    public static void Open()
    {
        GetWindow<WarriorMuscleChecker>("Warrior Muscle Checker");
    }

    void OnGUI()
    {
        GUILayout.Label("Warrior Muscle Material Checker", EditorStyles.boldLabel);
        if (GUILayout.Button("Check Selected GameObjects"))
        {
            CheckSelected();
        }

        if (GUILayout.Button("Assign Default Procedural Map to Selected"))
        {
            AssignDefaultToSelected();
        }

        GUILayout.Space(8);
        GUILayout.Label("Instructions:");
        GUILayout.Label("- Select your warrior root in the Hierarchy and press 'Check Selected'.");
        GUILayout.Label("- The window will report any Renderers with missing muscle/occlusion textures or incorrect shader.");
        GUILayout.Label("- 'Assign Default...' will try to assign Assets/ProceduralMuscleMap.png if present.");
    }

    void CheckSelected()
    {
        var sel = Selection.gameObjects;
        if (sel == null || sel.Length == 0)
        {
            EditorUtility.DisplayDialog("No selection", "Please select one or more GameObjects in the Hierarchy.", "OK");
            return;
        }

        StringBuilder report = new StringBuilder();
        foreach (var go in sel)
        {
            report.AppendLine($"Checking: {go.name}");
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends == null || rends.Length == 0) { report.AppendLine("  No Renderer components found."); continue; }
            foreach (var r in rends)
            {
                report.AppendLine($"  Renderer: {r.gameObject.name} ({r.GetType().Name})");
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) { report.AppendLine("    No materials assigned."); continue; }
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null)
                    {
                        report.AppendLine($"    Material[{i}] is null");
                        continue;
                    }
                    report.AppendLine($"    Material[{i}]: {mat.name} (Shader: {mat.shader.name})");
                    if (mat.shader == null || mat.shader.name != "Custom/MuscularWarriorShader")
                    {
                        report.AppendLine("      -> Shader is not Custom/MuscularWarriorShader (muscle shader may not be applied)");
                    }
                    // check required properties
                    CheckProp(mat, "_MuscleDefinitionTex", report);
                    CheckProp(mat, "_OcclusionMap", report);
                    // Normal map optional
                    if (mat.HasProperty("_NormalMap"))
                    {
                        CheckProp(mat, "_NormalMap", report);
                    }
                    if (mat.HasProperty("_MuscleStrength"))
                    {
                        float val = mat.GetFloat("_MuscleStrength");
                        report.AppendLine($"      _MuscleStrength = {val}");
                    }
                }
            }
        }

        // show in dialog and console
        Debug.Log(report.ToString());
        EditorUtility.DisplayDialog("Check Results", "Check results were written to the Console (Console.log)", "OK");
    }

    void CheckProp(Material mat, string prop, StringBuilder report)
    {
        if (!mat.HasProperty(prop))
        {
            report.AppendLine($"      -> Missing property: {prop}");
            return;
        }
        var tex = mat.GetTexture(prop);
        if (tex == null)
        {
            report.AppendLine($"      -> Property {prop} is null (texture not assigned)");
        }
        else
        {
            report.AppendLine($"      -> Property {prop} assigned: {tex.name}");
        }
    }

    void AssignDefaultToSelected()
    {
        string defaultPath = "Assets/ProceduralMuscleMap.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(defaultPath);
        if (tex == null)
        {
            EditorUtility.DisplayDialog("Texture not found", $"Could not find {defaultPath}. Generate it first via Window -> Procedural Muscle Map Generator.", "OK");
            return;
        }

        var sel = Selection.gameObjects;
        if (sel == null || sel.Length == 0)
        {
            EditorUtility.DisplayDialog("No selection", "Please select one or more GameObjects in the Hierarchy.", "OK");
            return;
        }

        foreach (var go in sel)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null) continue;
                    if (mat.HasProperty("_MuscleDefinitionTex") && mat.GetTexture("_MuscleDefinitionTex") == null)
                    {
                        mat.SetTexture("_MuscleDefinitionTex", tex);
                        changed = true;
                    }
                    // if occlusion prop exists, set the same texture as quick fallback
                    if (mat.HasProperty("_OcclusionMap") && mat.GetTexture("_OcclusionMap") == null)
                    {
                        mat.SetTexture("_OcclusionMap", tex);
                        changed = true;
                    }
                    if (changed)
                    {
                        EditorUtility.SetDirty(mat);
                    }
                }
            }
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Assigned", "Default muscle map assigned where missing.", "OK");
    }
}
