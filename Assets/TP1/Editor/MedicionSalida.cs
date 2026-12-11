using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TP1.EditorTools
{
    // Graba la salida final de Wwise (después del Master Audio Bus) durante un recorrido
    // automático por todas las zonas, para medir picos y sonoridad del juego real.
    // "Sin limiter" saca el Peak Limiter del Master en tiempo de ejecución para ver si la mezcla
    // se pasaría sola; "con limiter" mide lo que sale de verdad. Escribe un WAV y un JSON con los
    // tramos del recorrido en <proyecto>/MedicionSalida.
    public static class MedicionSalida
    {
        struct Step { public string name; public float seconds; public System.Action<ForestExplorer> enter; public Vector2 move; public bool run; }

        static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "MedicionSalida"));
        static bool withLimiter;
        static List<Step> steps;
        static int index;
        static double stepStart, captureStart;
        static readonly List<string> log = new List<string>();
        static string wavPath;

        [MenuItem("TP1/Medir salida/Con limiter")]
        static void WithLimiter() => Begin(true);

        [MenuItem("TP1/Medir salida/Sin limiter")]
        static void WithoutLimiter() => Begin(false);

        const string Pending = "TP1_MedicionSalida";

        static void Begin(bool limiter)
        {
            Directory.CreateDirectory(Folder);
            // Entrar a Play recarga el dominio: el pedido viaja en SessionState
            SessionState.SetInt(Pending, limiter ? 2 : 1);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetInt(Pending, 0) > 0)
            {
                withLimiter = SessionState.GetInt(Pending, 0) == 2;
                SessionState.EraseInt(Pending);
                index = -1;
                log.Clear();
                stepStart = EditorApplication.timeSinceStartup;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            if (change == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= Tick;
        }

        static Vector3 Ground(float x, float z, float lift = 1f)
        {
            Physics.Raycast(new Vector3(x, 100, z), Vector3.down, out var hit, 300);
            return hit.point + Vector3.up * lift;
        }

        static void Face(ForestExplorer e, Vector3 toward)
        {
            var d = Vector3.ProjectOnPlane(toward - e.transform.position, Vector3.up);
            if (d.sqrMagnitude > .01f) e.transform.rotation = Quaternion.LookRotation(d);
        }

        static void InFrontOf(ForestExplorer e, string bard, float distance)
        {
            var b = GameObject.Find("13 · Bardos/" + bard).transform;
            e.Teleport(Ground(b.position.x + b.forward.x * distance, b.position.z + b.forward.z * distance));
            Face(e, b.position);
        }

        static List<Step> Tour() => new List<Step>
        {
            new Step { name = "Bosque caminando", seconds = 8, move = Vector2.up, enter = e => { e.ResetExplorer(); } },
            new Step { name = "Bosque corriendo", seconds = 7, move = Vector2.up, run = true },
            new Step { name = "Vado del río", seconds = 7, move = Vector2.up, enter = e => { e.Teleport(Ground(4.5f, 3)); Face(e, Ground(12, 9)); } },
            new Step { name = "Bardo del bosque", seconds = 9, enter = e => InFrontOf(e, "Bardo del bosque", 3) },
            new Step { name = "Cueva", seconds = 9, move = Vector2.up, enter = e => { e.Teleport(new Vector3(17, 2, 26)); Face(e, new Vector3(17, 2, 40)); } },
            new Step { name = "Entrada del cañón", seconds = 8, move = Vector2.up, run = true, enter = e => { e.Teleport(Ground(-30, -9)); Face(e, Ground(-60, -7)); } },
            new Step { name = "Cañón adentro", seconds = 9, move = Vector2.up, run = true, enter = e => { e.Teleport(Ground(-62, -6)); Face(e, Ground(-85, 10)); } },
            new Step { name = "Bardo del cañón", seconds = 9, enter = e => InFrontOf(e, "Bardo del cañón", 3) },
            new Step { name = "Peor caso: río, herido, agotado, música a pleno", seconds = 10, move = Vector2.up, run = true,
                       enter = e => { e.Teleport(Ground(6, -14)); Face(e, Ground(6, 20)); e.SetHealth(10); e.stamina = 0; } },
        };

        static void Tick()
        {
            var e = Object.FindFirstObjectByType<ForestExplorer>();
            if (!EditorApplication.isPlaying || !e) return;
            double now = EditorApplication.timeSinceStartup;
            if (index < 0)
            {
                if (!e.AudioReady || now - stepStart < 2.5) return;
                if (!withLimiter) AkUnitySoundEngine.SetBusEffect("Master Audio Bus", 0, 0);
                wavPath = Path.Combine(Folder, withLimiter ? "salida_con_limiter.wav" : "salida_sin_limiter.wav");
                AkUnitySoundEngine.StartOutputCapture(wavPath);
                captureStart = now;
                steps = Tour();
                Next(e, now);
                return;
            }
            var step = steps[index];
            e.autoMove = step.move;
            e.autoRun = step.run;
            if (now - stepStart >= step.seconds)
            {
                if (index + 1 < steps.Count) Next(e, now);
                else Finish(e, now);
            }
        }

        static void Next(ForestExplorer e, double now)
        {
            index++;
            stepStart = now;
            var step = steps[index];
            step.enter?.Invoke(e);
            AkUnitySoundEngine.AddOutputCaptureMarker(step.name);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            log.Add($"{{\"tramo\": \"{step.name}\", \"desde\": {(now - captureStart).ToString("0.000", inv)}, \"hasta\": {(now - captureStart + step.seconds).ToString("0.000", inv)}}}");
        }

        static void Finish(ForestExplorer e, double now)
        {
            e.autoMove = Vector2.zero;
            e.autoRun = false;
            AkUnitySoundEngine.StopOutputCapture();
            File.WriteAllText(Path.ChangeExtension(wavPath, ".json"), "[\n" + string.Join(",\n", log) + "\n]");
            Debug.Log($"TP1: medición {(withLimiter ? "con" : "sin")} limiter grabada en {wavPath}");
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
        }
    }
}
