using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>A flickering lantern: its light and glow waver, and a weak one drops out now and then.</summary>
    [DisallowMultipleComponent]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField] private Light lamp;
        [SerializeField, Tooltip("Glow shape that swells and shrinks with the light (optional).")] private Transform glow;
        [SerializeField, Range(0f, 1f)] private float amount = 0.5f;
        [SerializeField, Min(0.1f)] private float speed = 9f;
        [SerializeField, Range(0f, 1f), Tooltip("How often the light drops out almost completely.")] private float dropouts = 0f;

        private float baseIntensity;
        private Vector3 baseScale;
        private float seed;

        private void Awake()
        {
            if (lamp != null) baseIntensity = lamp.intensity;
            if (glow != null) baseScale = glow.localScale;
            seed = Random.value * 100f;
        }

        private void OnDisable()
        {
            if (glow != null) glow.localScale = baseScale; // put back, so a restarted day starts from the same shape
            if (lamp != null) lamp.intensity = baseIntensity;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * speed, seed);
            float level = 1f - amount + amount * 2f * n;
            if (dropouts > 0f && Mathf.PerlinNoise(Time.time * 2.3f, seed + 17f) < dropouts) level *= 0.12f;
            if (lamp != null) lamp.intensity = baseIntensity * level;
            if (glow != null) glow.localScale = baseScale * Mathf.Lerp(0.6f, 1.08f, Mathf.Clamp01(level));
        }
    }
}
