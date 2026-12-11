using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TP1.EditorTools
{
    // Dos bardos tocando la lira en rincones apartados: uno en un claro del bosque, al este del
    // río, y otro al fondo del cañón. Cada uno sentado en una roca, con su lira y su grabación
    // como emisor 3D. Se puede correr varias veces: rehace el grupo "13 · Bardos".
    public static class BardosPass
    {
        const string Art = "Assets/TP1/Art/Meshy/";
        const string Generated = "Assets/TP1/Generated/";
        const string GroupName = "13 · Bardos";

        struct Bard
        {
            public string name, model, lyreModel, seatModel, playEvent, stopEvent;
            public Vector2 spot, faceToward;
        }

        static readonly Bard[] Bards =
        {
            new Bard { name = "Bardo del bosque", model = "BardoBosque", lyreModel = "LiraBosque", seatModel = "RocaMusgo",
                       playEvent = "Play_Lira_Bosque", stopEvent = "Stop_Lira_Bosque",
                       spot = new Vector2(18, -17), faceToward = new Vector2(8, -10) },
            new Bard { name = "Bardo del cañón", model = "BardoDesierto", lyreModel = "LiraDesierto", seatModel = "RocasDesierto",
                       playEvent = "Play_Lira_Desierto", stopEvent = "Stop_Lira_Desierto",
                       spot = new Vector2(-93, -13), faceToward = new Vector2(-75, 0) },
        };

        [MenuItem("TP1/Bardos")]
        public static void Run()
        {
            foreach (var m in new[] { "BardoBosque", "BardoDesierto", "LiraBosque", "LiraDesierto" }) ImportTextures(m);
            var old = GameObject.Find(GroupName);
            if (old) Object.DestroyImmediate(old);
            var probe = GameObject.Find("_PruebaBardo");
            if (probe) Object.DestroyImmediate(probe);

            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Bardos");
            foreach (var b in Bards) Place(b, group.transform);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("TP1: bardos ubicados.");
        }

        static void Place(Bard b, Transform parent)
        {
            var ground = Ground(b.spot);
            var face = new Vector3(b.faceToward.x - b.spot.x, 0, b.faceToward.y - b.spot.y);
            var root = new GameObject(b.name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(ground, Quaternion.LookRotation(face.normalized, Vector3.up));

            // Asiento: una roca del set, de 0.46 m de alto y más ancha que la cadera para que asome bajo la túnica
            var seat = Instantiate(Art + b.seatModel + "/" + b.seatModel + ".fbx", root, "Asiento");
            Fit(seat.transform, new Vector3(1.05f, .46f, .85f));
            seat.transform.localPosition = new Vector3(.05f, 0, -.14f);
            Sink(seat.transform, root.position.y);
            var seatMaterial = SceneMaterial(b.seatModel, seat.transform);
            if (seatMaterial) foreach (var r in seat.GetComponentsInChildren<Renderer>()) r.sharedMaterial = seatMaterial;
            foreach (var mf in seat.GetComponentsInChildren<MeshFilter>())
                if (!mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;

            var body = Instantiate(Art + b.model + "/" + b.model + ".fbx", root, "Cuerpo");
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Material(b.model);

            var lyre = Instantiate(Art + b.lyreModel + "/" + b.lyreModel + ".fbx", root, "Lira");
            Fit(lyre.transform, new Vector3(float.PositiveInfinity, .68f, float.PositiveInfinity));
            lyre.transform.localPosition = new Vector3(-.06f, .76f, .36f);
            // La raíz del FBX trae su propia rotación de importación: la inclinación se suma, no la reemplaza.
            lyre.transform.localRotation = Quaternion.Euler(-14, -12, 5) * lyre.transform.localRotation;
            foreach (var r in lyre.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Material(b.lyreModel);

            var collider = root.gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0, .65f, .1f);
            collider.radius = .4f;
            collider.height = 1.3f;

            var player = body.AddComponent<BardoTocando>();
            player.lyre = lyre.transform;
            player.playEvent = b.playEvent;
            player.stopEvent = b.stopEvent;
            player.RememberLyreRest();
            GameObjectUtility.SetStaticEditorFlags(seat, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        // El material que ya usa ese modelo en la escena (las rocas tienen su versión URP).
        static Material SceneMaterial(string model, Transform exclude)
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (!r.transform.IsChildOf(exclude) && r.sharedMaterial && r.sharedMaterial.shader.name.Contains("Universal")
                    && r.GetComponentInParent<Transform>().root.name != GroupName && HasAncestor(r.transform, model))
                    return r.sharedMaterial;
            return null;
        }

        static bool HasAncestor(Transform t, string name)
        {
            for (; t; t = t.parent) if (t.name == name) return true;
            return false;
        }

        static GameObject Instantiate(string path, Transform parent, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = name;
            return go;
        }

        static Vector3 Ground(Vector2 xz)
        {
            Physics.Raycast(new Vector3(xz.x, 100, xz.y), Vector3.down, out var hit, 300);
            return hit.point;
        }

        // Escala el objeto para que su caja mida "size" (infinito = mantener la proporción del eje Y)
        static void Fit(Transform t, Vector3 size)
        {
            t.localScale = Vector3.one;
            var b = Bounds(t);
            float sy = size.y / b.size.y;
            float sx = float.IsInfinity(size.x) ? sy : size.x / b.size.x;
            float sz = float.IsInfinity(size.z) ? sy : size.z / b.size.z;
            t.localScale = new Vector3(sx, sy, sz);
        }

        static void Sink(Transform t, float groundY)
        {
            var b = Bounds(t);
            t.position += Vector3.up * (groundY - .04f - b.min.y);
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Material Material(string model)
        {
            var path = Generated + model + "_URP.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = model + "_URP" };
                AssetDatabase.CreateAsset(mat, path);
            }
            var folder = Art + model + "/" + model + "_textures/" + model;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "_color.png"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "_normal.png");
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Metallic", 0);
            mat.SetFloat("_Smoothness", model.StartsWith("Lira") ? .4f : .25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ImportTextures(string model)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art + model }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool normal = path.EndsWith("_normal.png");
                bool data = path.Contains("_metallic") || path.Contains("_roughness");
                if (importer.maxTextureSize == 2048 && (importer.textureType == TextureImporterType.NormalMap) == normal) continue;
                importer.maxTextureSize = 2048;
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal && !data;
                importer.SaveAndReimport();
            }
        }
    }
}
