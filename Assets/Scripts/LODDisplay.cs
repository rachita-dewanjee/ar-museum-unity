using UnityEngine;
using TMPro;

// Shows which LOD level of the visible artefact is being drawn, and its triangle count.
public class LODDisplay : MonoBehaviour
{
    public TMP_Text label;
    public LODGroup[] groups;

    void Update()
    {
        if (!label) return;
        foreach (LODGroup g in groups)
        {
            if (g == null || !g.gameObject.activeInHierarchy) continue;
            LOD[] lods = g.GetLODs();
            for (int i = 0; i < lods.Length; i++)
                foreach (Renderer r in lods[i].renderers)
                    if (r != null && r.isVisible)
                    {
                        label.text = $"LOD {i}  ({Triangles(r):N0} triangles)";
                        return;
                    }
            label.text = "Culled (not drawn)";
            return;
        }
    }

    int Triangles(Renderer r)
    {
        MeshFilter mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return 0;
        long count = 0;
        for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
            count += mf.sharedMesh.GetIndexCount(s);
        return (int)(count / 3);
    }
}
