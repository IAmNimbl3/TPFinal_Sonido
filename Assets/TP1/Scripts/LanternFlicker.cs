using UnityEngine;

namespace TP1
{
    // Llama de farol: la intensidad respira despacio y tiembla un poco, cada farol a su ritmo.
    [RequireComponent(typeof(Light))]
    public class LanternFlicker : MonoBehaviour
    {
        [SerializeField, Range(0, .5f)] float depth = .18f;
        [SerializeField] float speed = 2.2f;

        Light lamp;
        float baseIntensity, seed;

        void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed + seed;
            float slow = Mathf.PerlinNoise(t * .35f, seed) - .5f;
            float fast = Mathf.PerlinNoise(t * 2.7f, seed + 7f) - .5f;
            lamp.intensity = baseIntensity * (1f + depth * (slow * 1.4f + fast * .6f));
        }
    }
}
