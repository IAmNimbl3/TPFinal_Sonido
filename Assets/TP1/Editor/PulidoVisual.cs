using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace TP1.Editor
{
    // Pasada de pulido visual: pasto en matas, partículas de ambiente por zona,
    // sondas de reflejo, faroles que titilan y volumen propio para la caverna.
    // Se puede volver a correr: reemplaza lo que creó la vez anterior.
    public static class PulidoVisual
    {
        const string Root = "Assets/TP1";
        const string Vfx = Root + "/Generated/VFX";
        const string Marker = "PulidoVisual_v1";

        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        [MenuItem("TP1/Pulido visual")]
        public static void Run()
        {
            if (Application.isPlaying) return;
            var world = GameObject.Find("BOSQUE SONORO — TP1").transform;
            if (!AssetDatabase.IsValidFolder(Vfx)) AssetDatabase.CreateFolder(Root + "/Generated", "VFX");

            Grass();
            var textures = Textures();
            var explorer = GameObject.Find("Explorador");
            var zone = Particles(world, explorer.transform, textures);
            SwapAtmosphere(explorer, zone);
            Lanterns(world);
            Probes(world);
            CaveVolume(world);

            var old = GameObject.Find(Marker);
            if (!old) new GameObject(Marker).transform.SetParent(world);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PULIDO_VISUAL listo");
        }

        // ---------- Pasto en matas de hojas curvas ----------
        public static void Grass()
        {
            var meadow = GameObject.Find("Praderas suaves");
            var terrain = GameObject.Find("Terreno").GetComponent<MeshCollider>();
            if (!meadow || !terrain) return;
            Random.InitState(2412);
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>(); var col = new List<Color>();
            Color lush = C("#2C4A22"), fresh = C("#4F7231"), dry = C("#7A783D");
            for (int i = 0; i < 21000; i++)
            {
                float x = Random.Range(-34f, 34f), z = Random.Range(-34f, 36f);
                float island = Mathf.PerlinNoise(x * .17f + 20, z * .17f + 30);
                float density = Mathf.InverseLerp(.40f, .68f, island) * .92f + .05f;
                density *= Mathf.InverseLerp(-31f, -25f, x);                    // se ralea hacia la arena
                if (Random.value > density) continue;
                if (ForestLayout.RiverDistance(x, z) < .35f || ForestLayout.PathDistance(x, z) < 1.4f) continue;
                if (x > 13 && x < 21 && z > 20) continue;                       // caverna
                if (x < -23 && Mathf.Abs(z + 8) < 6) continue;                  // cruce al cañón
                if (!terrain.Raycast(new Ray(new Vector3(x, 40, z), Vector3.down), out var hit, 80) || hit.normal.y < .8f) continue;

                float dryness = Mathf.PerlinNoise(x * .06f + 7, z * .06f + 3);
                Color tuft = Color.Lerp(Color.Lerp(lush, fresh, Random.value), dry, Mathf.SmoothStep(0, 1, dryness) * .35f);
                int blades = Random.Range(5, 9);
                float scale = .75f + .6f * island;
                for (int b = 0; b < blades; b++)
                {
                    Vector2 o = Random.insideUnitCircle * .08f;
                    Vector3 p = hit.point + new Vector3(o.x, -.01f, o.y);
                    float h = Random.Range(.12f, .32f) * scale, w = Random.Range(.022f, .04f), a = Random.value * Mathf.PI * 2;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w;
                    Vector3 lean = (new Vector3(o.x, 0, o.y).normalized + new Vector3(Random.Range(-.4f, .4f), 0, Random.Range(-.4f, .4f))) * h * Random.Range(.15f, .45f);
                    Vector3 mid = p + Vector3.up * h * .55f + lean * .3f, tip = p + Vector3.up * h + lean;
                    int k = v.Count;
                    v.AddRange(new[] { p - side, p + side, mid - side * .6f, mid + side * .6f, tip });
                    uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, .55f), new Vector2(1, .55f), new Vector2(.5f, 1) });
                    Color c = tuft * Random.Range(.85f, 1.12f); c.a = 1;
                    col.AddRange(new[] { c * .7f, c * .7f, c * .9f, c * .9f, c });
                    tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3, k + 2, k + 4, k + 3 });
                }
            }
            var mesh = new Mesh { name = "PraderasPulidas", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.SetUVs(0, uv); mesh.SetColors(col);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path = Root + "/Generated/PraderasPulidas.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, path);
            Undo.RecordObject(meadow.GetComponent<MeshFilter>(), "Pasto");
            meadow.GetComponent<MeshFilter>().sharedMesh = mesh;
            Debug.Log("Pasto: " + v.Count + " vértices");
        }

        // ---------- Texturas de partícula ----------
        class Tex { public Texture2D leaf, dot, haze; }

        static Tex Textures()
        {
            return new Tex
            {
                leaf = SaveTexture("Hoja", 64, (u, v) =>
                {
                    float y = (v + 1) * .5f;                                   // 0 = tallo, 1 = punta
                    float half = .62f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01((y - .12f) / .88f)), .75f);
                    float body = Mathf.Clamp01((half - Mathf.Abs(u)) * 14f) * (y > .12f ? 1 : 0);
                    float stem = (y <= .14f && Mathf.Abs(u) < .05f) ? 1 : 0;
                    float rib = 1 - .22f * Mathf.Clamp01(1 - Mathf.Abs(u) * 25f) - .1f * Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(y * 6 + Mathf.Abs(u) * 3, 1) - .5f) * 12f);
                    return new Color(rib, rib, rib, Mathf.Max(body, stem));
                }),
                dot = SaveTexture("Punto", 64, (u, v) =>
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Exp(-r * r * 6f) * Mathf.Clamp01((1 - r) * 4f);
                    return new Color(1, 1, 1, a);
                }),
                haze = SaveTexture("Bruma", 128, (u, v) =>
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    float n = Mathf.PerlinNoise(u * 2.2f + 5, v * 2.2f + 9) * .65f + Mathf.PerlinNoise(u * 5.1f + 1, v * 5.1f + 3) * .35f;
                    float a = Mathf.Clamp01(1 - r) * Mathf.Clamp01(1 - r);
                    return new Color(1, 1, 1, a * Mathf.SmoothStep(.2f, .8f, n));
                }),
            };
        }

        static Texture2D SaveTexture(string name, int size, System.Func<float, float, Color> f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    t.SetPixel(x, y, f((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1));
            t.Apply();
            string path = Vfx + "/" + name + ".png";
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.sRGBTexture = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material ParticleMat(string name, Texture2D tex, Color color, bool additive, float lit, float translucency = .6f, float soft = .4f)
        {
            string path = Vfx + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("TP1/AmbientParticle")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("TP1/AmbientParticle");
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", color);
            m.SetFloat("_Lit", lit); m.SetFloat("_Translucency", translucency); m.SetFloat("_SoftDistance", soft);
            m.SetFloat("_SrcBlend", additive ? (float)BlendMode.One : (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Partículas ----------
        struct Zone { public ParticleSystem leaves, motes, fireflies, sand, caveDust; }

        static Zone Particles(Transform world, Transform explorer, Tex tex)
        {
            foreach (var n in new[] { "Atmósfera del explorador", "12 · Partículas de ambiente" })
            { var o = GameObject.Find(n); if (o) Object.DestroyImmediate(o); }

            var follow = new GameObject("Atmósfera del explorador").transform;
            follow.SetParent(explorer, false);
            var fixedRoot = new GameObject("12 · Partículas de ambiente").transform;
            fixedRoot.SetParent(world, false);

            var z = new Zone();

            // Hojas de otoño que caen girando y quedan un rato en el suelo
            z.leaves = Emitter("Hojas que caen", follow, new Vector3(0, 9, 0),
                ParticleMat("HojasParticula", tex.leaf, Color.white, false, 1, .9f, .05f), 220);
            {
                var p = z.leaves; var main = p.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(10, 14);
                main.startSpeed = 0; main.gravityModifier = .035f;
                main.startSize = new ParticleSystem.MinMaxCurve(.09f, .16f);
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                main.startColor = new ParticleSystem.MinMaxGradient(Gradient(C("#B4471A"), C("#D99A2B"), C("#8E2A14"))) { mode = ParticleSystemGradientMode.RandomColor };
                var em = p.emission; em.rateOverTime = 14;
                var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34, 2, 34);
                var rot = p.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f); rot.y = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f); rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
                var vel = p.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(.25f, .6f); vel.y = new ParticleSystem.MinMaxCurve(-.35f, -.2f); vel.z = new ParticleSystem.MinMaxCurve(-.15f, .2f);
                var noise = p.noise; noise.enabled = true; noise.strength = .55f; noise.frequency = .35f; noise.scrollSpeed = .2f; noise.quality = ParticleSystemNoiseQuality.Medium;
                var col = p.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D;
                col.dampen = 1; col.bounce = 0; col.lifetimeLoss = 0; col.quality = ParticleSystemCollisionQuality.Medium; col.radiusScale = .3f;
                col.collidesWith = ~0; col.sendCollisionMessages = false;
                FadeInOut(p, .08f, .85f);
                var r = p.GetComponent<ParticleSystemRenderer>(); r.alignment = ParticleSystemRenderSpace.World;
            }

            // Polvo y polen que brillan donde les da el sol
            z.motes = Emitter("Polvo al sol", follow, new Vector3(0, 1.8f, 0),
                ParticleMat("PolvoSol", tex.dot, new Color(1f, .9f, .72f, .55f), true, 1, 1.4f, .2f), 260);
            {
                var p = z.motes; var main = p.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(6, 10); main.startSpeed = 0;
                main.startSize = new ParticleSystem.MinMaxCurve(.025f, .055f);
                var em = p.emission; em.rateOverTime = 32;
                var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 9;
                var noise = p.noise; noise.enabled = true; noise.strength = .18f; noise.frequency = .25f; noise.scrollSpeed = .1f;
                var vel = p.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(.05f, .15f); vel.y = new ParticleSystem.MinMaxCurve(-.02f, .05f); vel.z = new ParticleSystem.MinMaxCurve(-.05f, .05f);
                FadeInOut(p, .2f, .75f);
            }

            // Arena que el viento arrastra por el cañón
            z.sand = Emitter("Arena al viento", follow, new Vector3(0, .5f, 0),
                ParticleMat("ArenaViento", tex.haze, new Color(.86f, .70f, .50f, .16f), false, 1, .5f, .8f), 120);
            {
                var p = z.sand; var main = p.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(4, 6); main.startSpeed = 0;
                main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                var em = p.emission; em.rateOverTime = 22;
                var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30, .4f, 30);
                var vel = p.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(2.2f, 4f); vel.y = new ParticleSystem.MinMaxCurve(.05f, .2f); vel.z = new ParticleSystem.MinMaxCurve(-.6f, .6f);
                var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-.3f, .3f);
                var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.4f));
                FadeInOut(p, .25f, .6f);
            }

            // Luciérnagas sobre el río
            z.fireflies = Emitter("Luciérnagas del río", fixedRoot, new Vector3(4, 1.1f, 0),
                ParticleMat("Luciernaga", tex.dot, new Color(2.6f, 2.2f, .7f, 1), true, 0, 0, .1f), 70);
            {
                var p = z.fireflies; var main = p.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5, 9); main.startSpeed = 0;
                main.startSize = new ParticleSystem.MinMaxCurve(.05f, .09f);
                var em = p.emission; em.rateOverTime = 7;
                var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(13, 1.4f, 80);
                var noise = p.noise; noise.enabled = true; noise.strength = .6f; noise.frequency = .18f; noise.scrollSpeed = .15f;
                var c = p.colorOverLifetime; c.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.15f, .3f), new GradientAlphaKey(1, .45f), new GradientAlphaKey(.2f, .65f), new GradientAlphaKey(1, .8f), new GradientAlphaKey(0, 1) });
                c.color = g;
            }

            // Polvo tibio que flota entre los faroles de la caverna
            z.caveDust = Emitter("Polvo de la caverna", fixedRoot, new Vector3(17, 3, 32),
                ParticleMat("PolvoCueva", tex.dot, new Color(1.2f, .85f, .55f, .45f), true, 0, 0, .2f), 120);
            {
                var p = z.caveDust; var main = p.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(8, 12); main.startSpeed = 0;
                main.startSize = new ParticleSystem.MinMaxCurve(.02f, .045f);
                var em = p.emission; em.rateOverTime = 9;
                var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(9, 5, 20);
                var noise = p.noise; noise.enabled = true; noise.strength = .12f; noise.frequency = .2f; noise.scrollSpeed = .08f;
                FadeInOut(p, .2f, .7f);
            }
            return z;
        }

        static ParticleSystem Emitter(string name, Transform parent, Vector3 localPos, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.loop = true; main.prewarm = true; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortingFudge = 0; r.minParticleSize = 0; r.maxParticleSize = 1;
            return p;
        }

        static Gradient Gradient(params Color[] colors)
        {
            var g = new Gradient();
            var keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++) keys[i] = new GradientColorKey(colors[i], colors.Length == 1 ? 0 : i / (colors.Length - 1f));
            g.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return g;
        }

        static void FadeInOut(ParticleSystem p, float inEnd, float outStart)
        {
            var c = p.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, inEnd), new GradientAlphaKey(1, outStart), new GradientAlphaKey(0, 1) });
            c.color = g;
        }

        // ---------- Clima por zona en el explorador ----------
        static void SwapAtmosphere(GameObject explorer, Zone z)
        {
            var old = explorer.GetComponent<DesertAtmosphere>();
            if (old) Undo.DestroyObjectImmediate(old);
            var zone = explorer.GetComponent<ZoneAtmosphere>();
            if (!zone) zone = Undo.AddComponent<ZoneAtmosphere>(explorer);
            var so = new SerializedObject(zone);
            Fill(so.FindProperty("forestOnly"), z.leaves);
            Fill(so.FindProperty("desertOnly"), z.sand);
            Fill(so.FindProperty("outdoorOnly"), z.motes);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Fill(SerializedProperty list, params Object[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        // ---------- Faroles ----------
        static void Lanterns(Transform world)
        {
            foreach (var l in world.GetComponentsInChildren<Light>(true))
            {
                if (l.type != LightType.Point) continue;
                bool warm = l.color.r > l.color.b + .2f;
                if (warm && !l.GetComponent<LanternFlicker>()) Undo.AddComponent<LanternFlicker>(l.gameObject);
            }
        }

        // ---------- Sondas de reflejo ----------
        static void Probes(Transform world)
        {
            var root = world.Find("07 · Luz y atmósfera");
            foreach (var n in new[] { "Reflejo del bosque", "Reflejo de la caverna", "Reflejo del cañón" })
            { var o = GameObject.Find(n); if (o) Object.DestroyImmediate(o); }
            Probe("Reflejo del bosque", root, new Vector3(2, 3, 0), new Vector3(80, 30, 90), 0, false);
            Probe("Reflejo del cañón", root, new Vector3(-74, 4, 0), new Vector3(90, 30, 100), 0, false);
            Probe("Reflejo de la caverna", root, new Vector3(17, 3.2f, 32), new Vector3(15, 9, 24), 2, true);
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (rp)
            {
                var so = new SerializedObject(rp);
                var blend = so.FindProperty("m_ReflectionProbeBlending"); if (blend != null) blend.boolValue = true;
                var box = so.FindProperty("m_ReflectionProbeBoxProjection"); if (box != null) box.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Probe(string name, Transform parent, Vector3 pos, Vector3 size, int importance, bool box)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Baked;
            p.size = size; p.importance = importance; p.boxProjection = box; p.blendDistance = box ? 2 : 6;
            p.resolution = 256; p.hdr = true; p.intensity = 1;
            string folder = Root + "/Generated/Probes";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root + "/Generated", "Probes");
            Lightmapping.BakeReflectionProbe(p, folder + "/" + name + ".exr");
        }

        // ---------- Caverna: imagen más cálida, contraste y bloom de faroles ----------
        static void CaveVolume(Transform world)
        {
            var old = GameObject.Find("Volumen de la caverna"); if (old) Object.DestroyImmediate(old);
            var go = new GameObject("Volumen de la caverna");
            go.transform.SetParent(world.Find("10 · Cámara del eco"), true);
            go.transform.position = new Vector3(17, 4.5f, 32);
            go.layer = 2; // Ignore Raycast: que los pasos y la cámara no choquen con el trigger
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(14, 10, 24);
            var vol = go.AddComponent<Volume>(); vol.isGlobal = false; vol.priority = 10; vol.blendDistance = 4;
            string path = Root + "/Generated/CaveVolume.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!prof) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, path); }
            T Get<T>() where T : VolumeComponent { if (!prof.TryGet<T>(out var c)) { c = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(c, prof); c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; } return c; }
            var bloom = Get<Bloom>(); bloom.intensity.Override(.9f); bloom.threshold.Override(.8f); bloom.scatter.Override(.78f); bloom.tint.Override(new Color(1, .8f, .6f));
            var ca = Get<ColorAdjustments>(); ca.postExposure.Override(.35f); ca.contrast.Override(22); ca.saturation.Override(0);
            var wb = Get<WhiteBalance>(); wb.temperature.Override(14); wb.tint.Override(4);
            var st = Get<SplitToning>(); st.shadows.Override(new Color(.35f, .46f, .58f)); st.highlights.Override(new Color(.85f, .6f, .38f)); st.balance.Override(-20);
            var vg = Get<Vignette>(); vg.intensity.Override(.38f); vg.smoothness.Override(.5f);
            EditorUtility.SetDirty(prof);
            vol.sharedProfile = prof;
        }
    }
}
