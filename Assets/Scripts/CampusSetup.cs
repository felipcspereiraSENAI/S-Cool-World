using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class CampusSetup : MonoBehaviour
{
    [Header("Referências da Cena")]
    public Transform campusRoot;
    public Transform playerTransform;

    [Header("Materiais Base (Templates)")]
    public Material toonCleanTemplate;
    public Material groundToonMaterial;
    public Material outlineTemplate;
    public Material creaseTemplate;

    [Header("Nomes dos Nós e Parâmetros")]
    public string groundNodeName = "Ground";
    public string towersNodePrefix = "Torres";
    public float towerOutlineThickness = 0.048f;
    public float charOutlineThickness = 0.028f;
    public string walkableLayerName = "Walkable";

    void Awake()
    {
        ToonOutlineBuilder.SetGlobalDefaults();
        if (campusRoot == null) return;

        int walkableLayer = LayerMask.NameToLayer(walkableLayerName);

        Transform ground = FindExactIgnoreCase(campusRoot, groundNodeName);
        if (ground == null)
        {
            Debug.LogError($"Nó '{groundNodeName}' não encontrado dentro de '{campusRoot.name}'.");
            return;
        }

        // Configura o Ground (material slope + MeshCollider)
        foreach (var mf in ground.GetComponentsInChildren<MeshFilter>(true))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr != null && groundToonMaterial != null)
            {
                mr.sharedMaterial = groundToonMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
            EnsureMeshCollider(mf.gameObject, walkableLayer);
        }

        // Configura todos os nós Torres* (materiais toon + MeshCollider + contornos/arestas)
        var towerNodes = new List<Transform>();
        CollectTowerRoots(campusRoot, ground, towerNodes);

        foreach (var node in towerNodes)
        {
            foreach (var mf in node.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr != null && toonCleanTemplate != null)
                {
                    mr.sharedMaterials = ConvertMaterials(mr.sharedMaterials, enableRim: false);
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
                EnsureMeshCollider(mf.gameObject, walkableLayer);
            }

            ToonOutlineBuilder.Attach(node.gameObject, outlineTemplate, creaseTemplate, towerOutlineThickness, true);
        }

        // Configura material toon + rim light + contorno no personagem
        if (playerTransform != null)
        {
            foreach (var rend in playerTransform.GetComponentsInChildren<Renderer>(true))
            {
                if (toonCleanTemplate != null)
                    rend.sharedMaterials = ConvertMaterials(rend.sharedMaterials, enableRim: true);
            }
            ToonOutlineBuilder.Attach(playerTransform.gameObject, outlineTemplate, null, charOutlineThickness, false);

            // Spawn no centro do Ground
            Bounds b = CalculateBounds(ground);
            Vector3 origin = new Vector3(b.center.x, b.max.y + 50f, b.center.z);
            var cc = playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f))
                playerTransform.position = hit.point;
            else
                playerTransform.position = new Vector3(b.center.x, b.max.y, b.center.z);

            if (cc != null) cc.enabled = true;
        }
    }

    private Material[] ConvertMaterials(Material[] originals, bool enableRim)
    {
        var result = new Material[originals.Length];
        for (int i = 0; i < originals.Length; i++)
        {
            Material src = originals[i];
            Material mat = new Material(toonCleanTemplate);
            mat.SetFloat("_IsGround", 0f);
            mat.SetFloat("_EnableRim", enableRim ? 1f : 0f);

            if (src != null)
            {
                Texture tex = GetTextureFallback(src);
                Color col = GetColorFallback(src);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", col);
            }

            result[i] = mat;
        }
        return result;
    }

    private static Texture GetTextureFallback(Material m)
    {
        if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) return m.GetTexture("_BaseMap");
        if (m.HasProperty("baseColorTexture") && m.GetTexture("baseColorTexture") != null) return m.GetTexture("baseColorTexture");
        if (m.HasProperty("_MainTex")) return m.GetTexture("_MainTex");
        return null;
    }

    private static Color GetColorFallback(Material m)
    {
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        if (m.HasProperty("baseColorFactor")) return m.GetColor("baseColorFactor");
        if (m.HasProperty("_Color")) return m.GetColor("_Color");
        return Color.white;
    }

    private static void EnsureMeshCollider(GameObject go, int layer)
    {
        if (layer >= 0) go.layer = layer;
        if (go.GetComponent<Collider>() == null)
        {
            var mc = go.AddComponent<MeshCollider>();
            mc.convex = false;
        }
    }

    private static Transform FindExactIgnoreCase(Transform root, string targetName)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (string.Equals(t.name, targetName, StringComparison.OrdinalIgnoreCase))
                return t;
        }
        return null;
    }

    private void CollectTowerRoots(Transform current, Transform ground, List<Transform> results)
    {
        foreach (Transform child in current)
        {
            if (child == ground || child.IsChildOf(ground)) continue;
            if (child.name.StartsWith(towersNodePrefix, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(child);
                continue;
            }
            CollectTowerRoots(child, ground, results);
        }
    }

    private static Bounds CalculateBounds(Transform root)
    {
        var rends = root.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return new Bounds(root.position, Vector3.one);
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }
}