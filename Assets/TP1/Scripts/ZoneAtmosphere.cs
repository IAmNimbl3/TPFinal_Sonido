using UnityEngine;
using UnityEngine.Rendering;

namespace TP1
{
    // Mezcla el clima de cada zona según dónde está el explorador: la niebla del bosque
    // pasa a la del cañón, la caverna apaga la luz del cielo, y las partículas que
    // acompañan al jugador (hojas, arena) aparecen solo donde corresponden.
    public class ZoneAtmosphere : MonoBehaviour
    {
        [Header("Cañón")]
        [SerializeField] Color desertFog = new Color(.74f, .62f, .46f);
        [SerializeField] float desertFogDensity = .010f;
        [SerializeField] Vector2 desertStartEndX = new Vector2(-35, -60);

        [Header("Caverna")]
        [SerializeField] Color caveFog = new Color(.13f, .12f, .10f);
        [SerializeField] float caveFogDensity = .02f;
        [SerializeField, Range(0, 1)] float caveSkyLight = .4f;
        [SerializeField] float caveTransitionSeconds = 1.2f;

        [Header("Partículas por zona")]
        [SerializeField] ParticleSystem[] forestOnly = new ParticleSystem[0];
        [SerializeField] ParticleSystem[] desertOnly = new ParticleSystem[0];
        [SerializeField] ParticleSystem[] outdoorOnly = new ParticleSystem[0];

        Color forestFog;
        float forestFogDensity, skyReflection, cave;
        SphericalHarmonicsL2 skyAmbient;
        float[] forestRates, desertRates, outdoorRates;

        void Start()
        {
            forestFog = RenderSettings.fogColor;
            forestFogDensity = RenderSettings.fogDensity;
            skyAmbient = RenderSettings.ambientProbe;
            skyReflection = RenderSettings.reflectionIntensity;
            forestRates = RatesOf(forestOnly);
            desertRates = RatesOf(desertOnly);
            outdoorRates = RatesOf(outdoorOnly);
            cave = ForestLayout.InCave(transform.position) ? 1 : 0;
        }

        void LateUpdate()
        {
            Vector3 p = transform.position;
            float desert = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(desertStartEndX.x, desertStartEndX.y, p.x));
            cave = Mathf.MoveTowards(cave, ForestLayout.InCave(p) ? 1 : 0, Time.deltaTime / caveTransitionSeconds);
            float inside = Mathf.SmoothStep(0, 1, cave);

            Color outdoorFog = Color.Lerp(forestFog, desertFog, desert);
            float outdoorDensity = Mathf.Lerp(forestFogDensity, desertFogDensity, desert);
            RenderSettings.fogColor = Color.Lerp(outdoorFog, caveFog, inside);
            RenderSettings.fogDensity = Mathf.Lerp(outdoorDensity, caveFogDensity, inside);
            RenderSettings.ambientProbe = skyAmbient * Mathf.Lerp(1, caveSkyLight, inside);
            RenderSettings.reflectionIntensity = skyReflection * Mathf.Lerp(1, caveSkyLight, inside);

            Scale(forestOnly, forestRates, (1 - desert) * (1 - inside));
            Scale(desertOnly, desertRates, desert * (1 - inside));
            Scale(outdoorOnly, outdoorRates, 1 - inside);
        }

        void OnDisable()
        {
            if (!Application.isPlaying || forestRates == null) return;
            RenderSettings.fogColor = forestFog;
            RenderSettings.fogDensity = forestFogDensity;
            RenderSettings.ambientProbe = skyAmbient;
            RenderSettings.reflectionIntensity = skyReflection;
        }

        static float[] RatesOf(ParticleSystem[] systems)
        {
            var rates = new float[systems.Length];
            for (int i = 0; i < systems.Length; i++)
                if (systems[i]) rates[i] = systems[i].emission.rateOverTimeMultiplier;
            return rates;
        }

        static void Scale(ParticleSystem[] systems, float[] rates, float weight)
        {
            for (int i = 0; i < systems.Length; i++)
            {
                if (!systems[i]) continue;
                var emission = systems[i].emission;
                emission.rateOverTimeMultiplier = rates[i] * weight;
            }
        }
    }
}
