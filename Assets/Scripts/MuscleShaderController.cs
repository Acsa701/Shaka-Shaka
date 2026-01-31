using UnityEngine;

[ExecuteAlways]
[AddComponentMenu("Muscle/Muscle Shader Controller")]
public class MuscleShaderController : MonoBehaviour
{
    [Header("Maps")]
    public Texture2D muscleDefinition;
    public Texture2D occlusionMap;
    public Texture2D normalMap;

    [Header("Strengths")]
    [Range(0f, 5f)] public float muscleStrength = 1.0f;
    [Range(0f, 8f)] public float rimPower = 3.0f;
    public Color rimColor = Color.white;
    [Range(0f,1f)] public float glossiness = 0.35f;
    [Range(0f,2f)] public float specularStrength = 0.6f;

    void OnValidate()
    {
        ApplyToMaterials();
    }

    void Start()
    {
        ApplyToMaterials();
    }

    public void ApplyToMaterials()
    {
        var rends = GetComponentsInChildren<Renderer>(true);
        foreach (var r in rends)
        {
            var mats = r.sharedMaterials;
            if (mats == null) continue;
            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (mat == null) continue;
                if (mat.shader == null) continue;
                if (mat.shader.name != "Custom/MuscularWarriorShader") continue;

                if (muscleDefinition != null && mat.HasProperty("_MuscleDefinitionTex")) mat.SetTexture("_MuscleDefinitionTex", muscleDefinition);
                if (occlusionMap != null && mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", occlusionMap);
                if (normalMap != null && mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normalMap);

                if (mat.HasProperty("_MuscleStrength")) mat.SetFloat("_MuscleStrength", muscleStrength);
                if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", rimPower);
                if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", rimColor);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", glossiness);
                if (mat.HasProperty("_SpecularStrength")) mat.SetFloat("_SpecularStrength", specularStrength);

                #if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(mat);
                #endif
            }
        }
    }
}
