using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Random = System.Random;

public static class RamkundPlantingPass
{
    const string Art = "Assets/_Snan/Art/Environment/Planting/";
    const string ScenePath = "Assets/_Snan/Scenes/Ram_kund1.unity";

    static Texture2D Read(string path)
    {
        var texture = new Texture2D(2, 2);
        if (!texture.LoadImage(File.ReadAllBytes(path))) throw new IOException(path);
        return texture;
    }

    static Material LeafMaterial(string id)
    {
        string prefix = Art + id + "/" + id;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(prefix + ".mat");
        if (mat != null) return mat;
        var rgb = Read(prefix + "_diff_1k.jpg");
        var alpha = Read(prefix + "_alpha_1k.png");
        var pixels = rgb.GetPixels32();
        var mask = alpha.GetPixels32();
        if (mask.Length != pixels.Length) throw new InvalidDataException(id);
        for (int i = 0; i < pixels.Length; i++) pixels[i].a = mask[i].r;
        rgb.SetPixels32(pixels);
        rgb.Apply();
        var path = prefix + "_foliage.png";
        File.WriteAllBytes(path, rgb.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(rgb);
        UnityEngine.Object.DestroyImmediate(alpha);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.mipMapsPreserveCoverage = true;
        importer.SaveAndReimport();
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        mat.SetFloat("_AlphaClip", 1);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_Cull", 0);
        mat.SetFloat("_Cutoff", .43f);
        mat.SetFloat("_Smoothness", .15f);
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.renderQueue = 2450;
        mat.enableInstancing = true;
        AssetDatabase.CreateAsset(mat, prefix + ".mat");
        return mat;
    }

    [MenuItem("Tools/Snan/Apply Ramkund corner planting and paving")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open Ram_kund1 before applying this pass.");
        if (GameObject.Find("Ramkund Corner Planting")) return;
        var ids = new[] { "grass_medium_02", "weed_plant_02" };
        var foliage = ids.Select(LeafMaterial).ToArray();
        var plants = ids.Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(Art + id + "/" + id + "_1k.fbx")
            .GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && f.sharedMesh.vertexCount > 8)
            .OrderBy(f => f.sharedMesh.vertexCount).ToArray()).ToArray();
        var walls = UnityEngine.Object.FindObjectsByType<MeshFilter>()
            .Where(f => f.name.StartsWith("BLD_") && f.name.EndsWith("_Walls") && f.gameObject.scene == scene)
            .OrderBy(f => f.name, StringComparer.Ordinal).ToArray();
        var group = new GameObject("Ramkund Corner Planting");
        var random = new Random(8759);
        int planted = 0;
        Physics.SyncTransforms();
        foreach (var wall in walls)
        {
            if (random.NextDouble() > .45) continue;
            var bounds = wall.GetComponent<Renderer>().bounds;
            var direction = new Vector3(random.Next(2)*2-1, 0, random.Next(2)*2-1).normalized;
            var corner = wall.sharedMesh.vertices.Select(wall.transform.TransformPoint)
                .OrderByDescending(p => Vector3.Dot(p - bounds.center, direction)).First();
            for (int j = 0, count = random.Next(2, 6); j < count; j++)
            {
                var candidate = corner + direction * (.18f + (float)random.NextDouble()*.38f)
                    + Vector3.Cross(Vector3.up, direction) * ((float)random.NextDouble()-.5f)*1.4f;
                candidate.y = bounds.min.y + 3;
                var hits = Physics.RaycastAll(candidate, Vector3.down, 7, ~0, QueryTriggerInteraction.Ignore);
                var h = hits.OrderBy(x=>x.distance).FirstOrDefault();
                if (!h.collider || h.normal.y < .78f || h.point.y < .25f ||
                    Mathf.Abs(h.point.y-bounds.min.y)>2.8f ||
                    !(h.collider.name.StartsWith("Terrain") || h.collider.name.StartsWith("Plaza") || h.collider.name.Contains("Pathway"))) continue;
                int species = random.NextDouble() < .73 ? 0 : 1;
                var src = plants[species][random.Next(plants[species].Length)];
                var leaf = new GameObject(ids[species]);
                leaf.transform.SetParent(group.transform);
                leaf.transform.rotation = Quaternion.Euler(0, random.Next(360), 0)*src.transform.rotation;
                var mesh = src.sharedMesh;
                leaf.AddComponent<MeshFilter>().sharedMesh = mesh;
                var rend = leaf.AddComponent<MeshRenderer>();
                rend.sharedMaterials = Enumerable.Repeat(foliage[species],mesh.subMeshCount).ToArray();
                leaf.transform.localScale = src.transform.lossyScale;
                var height = (species==0?.12f:.22f) + (float)random.NextDouble()*.19f;
                leaf.transform.localScale *= height/Mathf.Max(.001f,rend.bounds.size.y);
                var basePoint = rend.bounds.center;
                basePoint.y = rend.bounds.min.y;
                leaf.transform.position += h.point - basePoint - Vector3.up*.012f;
                planted++;
            }
        }
        if(planted==0) throw new InvalidOperationException("No supported corner planting positions.");
        int paved=0;
        var filters=UnityEngine.Object.FindObjectsByType<MeshFilter>();
        var plaza=GameObject.Find("Plaza_Ramkund_NorthTerrace").GetComponent<Renderer>().sharedMaterial;
        foreach(var f in filters.Where(f=>f.gameObject.scene==scene && f.GetComponent<Renderer>()?.sharedMaterial==plaza))
        {
            var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);
            var vertices=mesh.vertices;
            var normals=mesh.normals;
            var uv=mesh.uv;
            if(uv.Length!=vertices.Length) uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++){
                var n=f.transform.localToWorldMatrix.inverse.transpose.MultiplyVector(normals[i]).normalized;
                var p=f.transform.TransformPoint(vertices[i]);
                uv[i]=Mathf.Abs(n.y)>.55f ? new Vector2(p.x,p.z)*.5f :
                    (Mathf.Abs(n.x)>Mathf.Abs(n.z)?new Vector2(p.z,p.y):new Vector2(p.x,p.y))*.5f;
            }
            mesh.uv=uv;
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Art+"Paving_"+paved+".asset"));
            f.sharedMesh=mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(f);
            paved++;
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        Debug.Log($"RAMKUND_ART_SAVED plants={planted} pavingMeshes={paved}");
    }

}
