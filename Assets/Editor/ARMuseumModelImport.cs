using UnityEditor;

// Import settings for the laser scans: use the baked smooth normals so the surfaces
// look smooth instead of speckled/faceted.
public class ARMuseumModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Models/")) return;
        var importer = (ModelImporter)assetImporter;
        // The OBJ files carry smooth, outward-facing vertex normals baked by the LOD script
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.None;
        importer.isReadable = false;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.meshOptimizationFlags = MeshOptimizationFlags.Everything;
    }
}
