using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TP1.EditorTools
{
    // Arreglos sobre la escena armada: carteles cuyo texto se salía del panel y una
    // linterna que casi no iluminaba. Se puede correr varias veces: mide lo que hay y recalcula.
    public static class ArreglosRecorrido
    {
        [MenuItem("TP1/Arreglos del recorrido")]
        public static void Run()
        {
            int signs = FitSigns();
            TuneFlashlight();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"TP1: {signs} carteles ajustados, linterna ajustada.");
        }

        // ---------- Carteles ----------

        const string TextMaterialPath = "Assets/TP1/Generated/TextoCartel.mat";

        static int FitSigns()
        {
            var meshes = Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var material = TextMaterial(meshes.First().font);
            foreach (var t in meshes)
            {
                var r = t.GetComponent<MeshRenderer>();
                Undo.RecordObject(r, "Material de cartel");
                r.sharedMaterial = material;
            }
            PlaceCaveSign();
            var roots = meshes.Select(t => t.transform.parent).Where(p => p != null).Distinct().ToList();
            foreach (var root in roots) FitSign(root);
            return roots.Count;
        }

        static Material TextMaterial(Font font)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TextMaterialPath);
            if (!material)
            {
                material = new Material(Shader.Find("TP1/WorldText")) { name = "TextoCartel" };
                AssetDatabase.CreateAsset(material, TextMaterialPath);
            }
            material.mainTexture = font.material.mainTexture;
            EditorUtility.SetDirty(material);
            return material;
        }

        // El cartel de la cueva había quedado metido en la pared de roca de la entrada:
        // se lo pasa al costado del sendero, antes de la boca, mirando a quien llega.
        static void PlaceCaveSign()
        {
            var sign = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "CUEVA DEL ECO" && t.GetComponentInChildren<TextMesh>());
            if (!sign) return;
            var spot = new Vector3(15.6f, 0, 13.6f);
            var terrain = GameObject.Find("Terreno").GetComponent<Collider>();
            if (terrain.Raycast(new Ray(spot + Vector3.up * 30, Vector3.down), out var ground, 60)) spot.y = ground.point.y;
            Undo.RecordObject(sign, "Mover cartel de la cueva");
            sign.SetPositionAndRotation(spot, Quaternion.Euler(0, 32.5f, 0));
        }

        static void FitSign(Transform root)
        {
            var board = root.Cast<Transform>().Where(c => c.GetComponent<MeshRenderer>() && !c.GetComponent<TextMesh>())
                .OrderByDescending(c => c.localScale.x).First();
            if (board.name == "Panel")
            {
                // Los carteles del bosque eran angostos para sus títulos: se ensanchan un poco
                // y los postes acompañan los bordes del panel.
                Undo.RecordObject(board, "Ajustar cartel");
                var s = board.localScale; s.x = Mathf.Max(s.x, 3f); board.localScale = s;
                foreach (Transform post in root)
                    if (post.name == "Poste")
                    {
                        Undo.RecordObject(post, "Ajustar cartel");
                        var p = post.localPosition; p.x = Mathf.Sign(p.x) * (s.x * .5f - .35f); post.localPosition = p;
                    }
            }

            var texts = root.GetComponentsInChildren<TextMesh>().OrderByDescending(t => t.transform.localPosition.y).ToList();
            float innerWidth = board.localScale.x * .86f, innerHeight = board.localScale.y * .8f, gap = board.localScale.y * .05f;

            // Se mide con el cartel derecho para que el giro no infle las cajas.
            var savedRotation = root.rotation;
            root.rotation = Quaternion.identity;
            float unit = root.lossyScale.x;
            var sizes = texts.Select(t => { var b = t.GetComponent<Renderer>().bounds.size / unit; return new Vector2(b.x, b.y); }).ToList();
            root.rotation = savedRotation;

            var scales = sizes.Select(s => Mathf.Min(1, innerWidth / s.x)).ToList();
            float total = sizes.Select((s, i) => s.y * scales[i]).Sum() + gap * (texts.Count - 1);
            if (total > innerHeight)
            {
                float k = innerHeight / total;
                for (int i = 0; i < scales.Count; i++) scales[i] *= k;
                total = innerHeight;
            }

            float top = board.localPosition.y + total * .5f;
            for (int i = 0; i < texts.Count; i++)
            {
                Undo.RecordObject(texts[i], "Ajustar cartel");
                Undo.RecordObject(texts[i].transform, "Ajustar cartel");
                texts[i].characterSize *= scales[i];
                float height = sizes[i].y * scales[i];
                var p = texts[i].transform.localPosition;
                p.y = top - height * .5f;
                // 2.5 cm delante de la cara del panel: con medio centímetro el texto parpadeaba contra la madera.
                p.z = board.localPosition.z - board.localScale.z * .5f - .025f / unit;
                texts[i].transform.localPosition = p;
                top -= height + gap;
            }
        }

        // ---------- Linterna ----------

        static void TuneFlashlight()
        {
            var lamp = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(l => l.name == "Linterna");
            if (!lamp) return;
            Undo.RecordObject(lamp, "Linterna");
            // Con intensidad 5 a 6 m quedaba en 0.14: no le ganaba ni a la luz de la cueva.
            lamp.intensity = 45;
            lamp.range = 32;
            lamp.spotAngle = 52;
            lamp.innerSpotAngle = 22;
            lamp.color = new Color(1f, .93f, .80f);
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = .9f;
        }
    }
}
