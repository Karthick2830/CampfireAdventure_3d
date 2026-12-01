using CampfireAdventure.Campfire;
using UnityEngine;

namespace CampfireAdventure.Environment
{
    /// <summary>Keeps a decorative campfire burning: drives the existing <see cref="FlameFlicker"/> and plays its particles.</summary>
    [RequireComponent(typeof(FlameFlicker))]
    public sealed class EnvCampfireLit : MonoBehaviour
    {
        private void Start()
        {
            GetComponent<FlameFlicker>().Intensity = 1f;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Play();
        }
    }
}
