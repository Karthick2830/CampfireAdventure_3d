using UnityEngine;

namespace CampfireAdventure.Story
{
    /// <summary>
    /// Small polish for the story: dust puffs and footstep sounds when the feet land, a sparkle and a pop when something is picked up,
    /// a ding on every rep and a little fanfare when a movement is finished. The sounds are synthesised here (no audio files needed);
    /// the particles are built from two materials set by the editor setup.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryFx : MonoBehaviour
    {
        public static StoryFx Instance { get; private set; }

        [SerializeField, Tooltip("The character's Animator (feet are watched for footsteps).")] private Animator animator;
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

        private AudioSource[] voices;
        private int nextVoice;
        private AudioClip[] steps; private AudioClip pop, plop, ding, fanfare, rustle;
        private float speed; private Vector3 speedLast;

        private Transform leftToes, rightToes;
        private bool leftDown = true, rightDown = true;
        private Vector3 lastRoot;
        private float lastStepTime;

        public enum Sound { Step, Pop, Plop, Ding, Fanfare, Rustle }

        private void Awake()
        {
            Instance = this;
            BuildSounds();
            voices = new AudioSource[6];
            for (int i = 0; i < voices.Length; i++)
            {
                var go = new GameObject("StoryFx_Voice" + i); go.transform.SetParent(transform, false);
                voices[i] = go.AddComponent<AudioSource>();
                voices[i].playOnAwake = false; voices[i].spatialBlend = 0.4f; voices[i].dopplerLevel = 0f; voices[i].rolloffMode = AudioRolloffMode.Linear; voices[i].maxDistance = 40f;
            }
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
            }
            lastRoot = transform.position;
        }

        // ---------- footsteps ----------

        private void LateUpdate()
        {
            UpdateSpeed();
            if (leftToes == null || rightToes == null) return;
            float ground = transform.position.y;
            Foot(leftToes, ref leftDown, ground);
            Foot(rightToes, ref rightDown, ground);
        }

        private void UpdateSpeed()
        {
            Vector3 now = transform.position; Vector3 d = now - speedLast; d.y = 0f; speedLast = now;
            float v = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
            if (v > 12f) v = 0f;   // a jump to a new place is not a walk
            speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        private void Foot(Transform toes, ref bool down, float ground)
        {
            float h = toes.position.y - ground;
            if (down && h > 0.075f) down = false;
            else if (!down && h < 0.04f)
            {
                down = true;
                if (Time.time - lastStepTime < 0.08f || Time.timeScale == 0f) return;
                lastStepTime = Time.time;
                var p = toes.position; p.y = ground + 0.02f;
                // every foot that lands makes its own step: running steps hit harder, a small step on the spot is soft
                bool running = speed > 1.2f;
                Play(Sound.Step, p, running ? 0.75f : 0.45f, Random.Range(0.9f, 1.12f));
            }
        }

        // ---------- sounds ----------

        public void Picked(Vector3 at) => Play(Sound.Pop, at, 0.7f, Random.Range(0.95f, 1.1f));

        public void Stowed(Vector3 at) { Play(Sound.Plop, at, 0.6f, Random.Range(0.9f, 1.05f)); Play(Sound.Rustle, at, 0.3f, Random.Range(0.9f, 1.1f)); }

        public void RepDone(Vector3 at) => Play(Sound.Ding, at, 0.55f, 1f);

        public void BeatDone(Vector3 at) => Play(Sound.Fanfare, at, 0.7f, 1f);

        public void Play(Sound sound, Vector3 at, float gain = 1f, float pitch = 1f)
        {
            AudioClip clip = sound switch
            {
                Sound.Step => steps[Random.Range(0, steps.Length)], Sound.Pop => pop, Sound.Plop => plop, Sound.Ding => ding, Sound.Fanfare => fanfare, _ => rustle,
            };
            if (clip == null || voices == null) return;
            var v = voices[nextVoice]; nextVoice = (nextVoice + 1) % voices.Length;
            v.transform.position = at; v.pitch = pitch; v.volume = gain * volume;
            v.clip = clip; v.Play();
        }

        // ---------- synthesised sounds ----------

        private void BuildSounds()
        {
            // a footstep on sand and grass: a short crunch of noise on top of a low thump; three slightly different ones so it never repeats exactly
            steps = new AudioClip[3];
            for (int v = 0; v < 3; v++)
            {
                int seed = 101 * (v + 1); float thump = 70f + 14f * v, crunch = 1f - 0.12f * v;
                steps[v] = Make("step" + v, 0.2f, (t, i) =>
                    (Noise(i + seed) * crunch * 0.55f * Mathf.Exp(-t * 34f) + Noise(i * 3 + seed) * 0.25f * Mathf.Exp(-t * 14f) * (0.5f + 0.5f * Mathf.Sin(t * 260f))
                     + Mathf.Sin(2f * Mathf.PI * thump * t) * 0.75f * Mathf.Exp(-t * 30f)) * Mathf.Min(1f, t * 600f));
            }
            pop = Make("pop", 0.16f, (t, i) => Mathf.Sin(2f * Mathf.PI * (420f * t + 2400f * t * t)) * Mathf.Exp(-t * 22f));
            plop = Make("plop", 0.22f, (t, i) => (Mathf.Sin(2f * Mathf.PI * (330f * t - 700f * t * t)) * 0.8f + Noise(i) * 0.15f) * Mathf.Exp(-t * 16f));
            ding = Make("ding", 0.6f, (t, i) => (Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1320f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 1760f * t)) * 0.45f * Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 400f));
            rustle = Make("rustle", 0.28f, (t, i) => Noise(i) * 0.35f * Mathf.Sin(Mathf.Min(1f, t / 0.28f) * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 90f)));
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            fanfare = Make("fanfare", 0.9f, (t, i) =>
            {
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float local = t - n * 0.11f;
                    if (local < 0f) continue;
                    sum += Mathf.Sin(2f * Mathf.PI * notes[n] * local) * Mathf.Exp(-local * 5.5f) * Mathf.Min(1f, local * 300f);
                }
                return sum * 0.35f;
            });
        }

        private static float Noise(int i) => (Hash(i) - 0.5f) * 2f;

        private static float Hash(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0xFFFFFF; }

        private static AudioClip Make(string name, float seconds, System.Func<float, int, float> sample)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float s = sample(i / (float)rate, i);
                low += (s - low) * 0.55f;   // a soft low-pass so nothing is harsh
                data[i] = Mathf.Clamp(low, -1f, 1f);
            }
            var clip = AudioClip.Create("StoryFx_" + name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
