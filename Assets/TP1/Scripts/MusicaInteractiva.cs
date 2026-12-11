using UnityEngine;
using UnityEngine.InputSystem;

namespace TP1
{
    // Presenta en Wwise el estado del explorador como música interactiva:
    //  - State Zona_Musical (Bosque, Cueva, Desierto) elige la playlist de MUS_Exploracion;
    //    Wwise cambia en el próximo compás, con el pre-entry del destino y la cola del origen.
    //  - RTPC Musica_Intensidad (0-100) sube mientras se explora y baja al quedarse quieto:
    //    los Leads entran y salen sobre la Base.
    //  - RTPC Distancia_Bardo baja la música al acercarse a un bardo que toca la lira.
    //  - La tecla M la prende y la apaga (Play_Musica / Stop_Musica con fundido de 2.5 s)
    //    y la preferencia queda guardada.
    [RequireComponent(typeof(ForestExplorer))]
    public class MusicaInteractiva : MonoBehaviour
    {
        const string PrefKey = "TP1_MusicaActiva";

        [SerializeField] Key toggleKey = Key.M;
        [Tooltip("Intensidad a la que tiende la música quieto, caminando y corriendo.")]
        [SerializeField] float idleIntensity = 10, walkIntensity = 65, runIntensity = 100;
        [Tooltip("Puntos de intensidad por segundo: sube rápido al moverse y baja lento al parar.")]
        [SerializeField] float riseRate = 14, fallRate = 5;

        public bool Enabled { get; private set; } = true;
        public float Intensity { get; private set; }

        ForestExplorer explorer;
        GameObject emitter;
        string zone;
        bool playing;

        void Awake()
        {
            explorer = GetComponent<ForestExplorer>();
            Enabled = PlayerPrefs.GetInt(PrefKey, 1) == 1;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame) Toggle();
            if (!explorer.AudioReady) return;

            if (zone != explorer.AmbientZone)
            {
                zone = explorer.AmbientZone;
                AkUnitySoundEngine.SetState("Zona_Musical", zone);
            }

            float target = explorer.Speed < .2f ? idleIntensity : explorer.IsSprinting ? runIntensity : walkIntensity;
            Intensity = Mathf.MoveTowards(Intensity, target, (target > Intensity ? riseRate : fallRate) * Time.deltaTime);
            AkUnitySoundEngine.SetRTPCValue("Musica_Intensidad", Intensity);
            // Cerca de un bardo la música se corre (curva en el bus Musica) para que se oiga su lira.
            AkUnitySoundEngine.SetRTPCValue("Distancia_Bardo", Mathf.Min(60, BardoTocando.NearestDistance(transform.position)));

            if (Enabled != playing) Apply();
        }

        public void Toggle()
        {
            Enabled = !Enabled;
            PlayerPrefs.SetInt(PrefKey, Enabled ? 1 : 0);
            if (explorer.AudioReady) Apply();
        }

        void Apply()
        {
            if (!emitter)
            {
                emitter = new GameObject("Musica");
                emitter.transform.SetParent(transform, false);
                emitter.AddComponent<AkGameObj>();
            }
            AkUnitySoundEngine.PostEvent(Enabled ? "Play_Musica" : "Stop_Musica", emitter);
            playing = Enabled;
        }

        void OnDisable()
        {
            if (playing && emitter && AkUnitySoundEngine.IsInitialized())
                AkUnitySoundEngine.PostEvent("Stop_Musica", emitter);
            playing = false;
        }
    }
}
