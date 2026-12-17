using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Player;
using UnityEngine;

namespace Synaptrace.Audio
{
    /// <summary>Original synthesized score and cues. No downloaded audio or external runtime required.</summary>
    public sealed class SynaptraceAudio : MonoBehaviour
    {
        private const string PreferencePrefix = "Synaptrace.Audio.";
        public static SynaptraceAudio Instance { get; private set; }
        public static float MasterVolume => PlayerPrefs.GetFloat(PreferencePrefix + "Master", 0.8f);
        public static float MusicVolume => PlayerPrefs.GetFloat(PreferencePrefix + "Music", 0.34f);
        public static float EffectsVolume => PlayerPrefs.GetFloat(PreferencePrefix + "Effects", 0.75f);

        private AudioSource music;
        private AudioSource effects;
        private AudioClip ambientClip, checkpointClip, relayClip, pickupClip, uiClip, completionClip;
        private AudioClip jumpClip, phaseClip, scatterClip, boltClip, reloadClip, downClip;
        private PlayerController player;
        private PlayerWeaponController weapon;
        private int previousAmmo = -1;
        private bool wasGrounded, wasPhasing, wasReloading;
        private float referenceRefreshAt;
        private GameFlowController.FlowState previousState;

        public static SynaptraceAudio EnsureExists()
        {
            if (Instance != null) return Instance;
            SynaptraceAudio existing = FindFirstObjectByType<SynaptraceAudio>();
            if (existing != null) return Instance = existing;
            return new GameObject("Synaptrace Original Soundscape").AddComponent<SynaptraceAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            music = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.spatialBlend = effects.spatialBlend = 0f;
            music.playOnAwake = effects.playOnAwake = false;
            ambientClip = BuildAmbient();
            checkpointClip = BuildCue("Checkpoint", new[] { 293.66f, 440f, 587.33f }, 0.62f, 0.1f);
            relayClip = BuildCue("Relay restored", new[] { 220f, 293.66f, 440f, 587.33f, 880f }, 1.7f, 0.13f);
            pickupClip = BuildCue("Memory fragment", new[] { 587.33f, 880f, 1174.66f }, 0.65f, 0.07f);
            uiClip = BuildCue("Interface", new[] { 660f, 880f }, 0.095f, 0.035f);
            completionClip = BuildCue("Network awakened", new[] { 146.83f, 220f, 293.66f, 440f, 587.33f, 880f }, 3.2f, 0.2f);
            jumpClip = BuildCue("Jump", new[] { 185f, 247f }, 0.13f, 0.05f);
            phaseClip = BuildCue("Phase", new[] { 440f, 293.66f, 146.83f }, 0.23f, 0.18f);
            scatterClip = BuildCue("Scatter", new[] { 95f, 65f }, 0.19f, 0.66f);
            boltClip = BuildCue("Charged bolt", new[] { 220f, 82.41f, 55f }, 0.45f, 0.4f);
            reloadClip = BuildCue("Reload", new[] { 330f, 440f }, 0.23f, 0.08f);
            downClip = BuildCue("Trace lost", new[] { 220f, 174.61f, 110f }, 0.65f, 0.17f);
            music.clip = ambientClip;
            ApplyVolumes();
            music.Play();
        }

        private void Update()
        {
            GameFlowController flow = GameFlowController.Instance;
            if (flow == null) return;
            float duck = flow.State == GameFlowController.FlowState.Playing ? 1f : 0.55f;
            music.volume = Mathf.Lerp(music.volume, MasterVolume * MusicVolume * duck, Time.unscaledDeltaTime * 3f);
            if (previousState != flow.State)
            {
                if (flow.State == GameFlowController.FlowState.PlayerDown) Play(downClip);
                if (flow.State == GameFlowController.FlowState.CampaignComplete) Play(completionClip);
                previousState = flow.State;
            }
            if (Time.unscaledTime >= referenceRefreshAt)
            {
                referenceRefreshAt = Time.unscaledTime + 1f;
                if (player == null) player = FindFirstObjectByType<PlayerController>();
                if (weapon == null) { weapon = FindFirstObjectByType<PlayerWeaponController>(); previousAmmo = -1; }
            }
            if (player == null) return;
            if (flow.IsGameplayActive)
            {
                if (wasGrounded && !player.IsGrounded && player.CurrentVelocity.y > 2f) Play(jumpClip, 0.5f);
                if (!wasPhasing && player.IsPhasing) Play(phaseClip, 0.75f);
                if (weapon != null)
                {
                    if (previousAmmo >= 0 && weapon.MagazineAmmo < previousAmmo)
                        Play(weapon.LastShotWasCharged ? boltClip : scatterClip, 0.7f);
                    if (wasReloading && !weapon.IsReloading) Play(reloadClip, 0.45f);
                }
            }
            wasGrounded = player.IsGrounded;
            wasPhasing = player.IsPhasing;
            if (weapon != null) { previousAmmo = weapon.MagazineAmmo; wasReloading = weapon.IsReloading; }
        }

        public static void SetVolumes(float master, float soundtrack, float soundEffects)
        {
            PlayerPrefs.SetFloat(PreferencePrefix + "Master", Mathf.Clamp01(master));
            PlayerPrefs.SetFloat(PreferencePrefix + "Music", Mathf.Clamp01(soundtrack));
            PlayerPrefs.SetFloat(PreferencePrefix + "Effects", Mathf.Clamp01(soundEffects));
            EnsureExists().ApplyVolumes();
            PlayerPrefs.Save();
        }

        public static void PlayCheckpoint() { SynaptraceAudio audio = EnsureExists(); audio.Play(audio.checkpointClip); }
        public static void PlayRelay() { SynaptraceAudio audio = EnsureExists(); audio.Play(audio.relayClip); }
        public static void PlayPickup() { SynaptraceAudio audio = EnsureExists(); audio.Play(audio.pickupClip); }
        public static void PlayUi() { SynaptraceAudio audio = EnsureExists(); audio.Play(audio.uiClip); }
        public static void PlayCompletion() { SynaptraceAudio audio = EnsureExists(); audio.Play(audio.completionClip); }

        private void ApplyVolumes()
        {
            if (music != null) music.volume = MasterVolume * MusicVolume;
            if (effects != null) effects.volume = MasterVolume * EffectsVolume;
        }

        private void Play(AudioClip clip, float gain = 1f)
        {
            if (effects != null && clip != null) effects.PlayOneShot(clip, gain);
        }

        private static AudioClip BuildCue(string name, float[] notes, float duration, float noiseLevel)
        {
            const int rate = 22050;
            float[] samples = new float[Mathf.CeilToInt(duration * rate)];
            uint random = 67123;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float progress = t / duration;
                int note = Mathf.Min(notes.Length - 1, (int)(progress * notes.Length));
                float envelope = Mathf.Min(t * 160f, 1f) * Mathf.Pow(1f - progress, 1.7f);
                float wave = Mathf.Sin(2f * Mathf.PI * notes[note] * t) + 0.24f * Mathf.Sin(4f * Mathf.PI * notes[note] * t);
                random = random * 1664525 + 1013904223;
                float noise = ((random >> 8) / 8388608f - 1f) * noiseLevel;
                samples[i] = (wave * 0.3f + noise) * envelope * 0.45f;
            }
            AudioClip clip = AudioClip.Create("Synaptrace / " + name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildAmbient()
        {
            const int rate = 22050;
            const float duration = 24f;
            float[] samples = new float[(int)(rate * duration)];
            // Frequencies are integer cycles over the loop; every layer joins without a click.
            float[] chord = { 110f, 146.833333f, 164.833333f, 220f, 293.666667f };
            float[] phrase = { 440f, 587.333333f, 659.333333f, 880f, 659.333333f, 587.333333f, 440f, 330f };
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float pad = 0f;
                for (int n = 0; n < chord.Length; n++)
                    pad += Mathf.Sin(2f * Mathf.PI * chord[n] * t) * (0.038f + 0.015f * Mathf.Sin(2f * Mathf.PI * t / duration + n));
                float beatTime = t % 1.5f;
                int note = (int)(t / 1.5f) % phrase.Length;
                float noteEnvelope = Mathf.Min(1f, beatTime * 12f) * Mathf.Exp(-beatTime * 4f);
                float arp = Mathf.Sin(2f * Mathf.PI * phrase[note] * beatTime) * noteEnvelope * 0.07f;
                // Smooth fade at the loop seam also keeps the arpeggio transition silent.
                float loopEnvelope = Mathf.Min(1f, Mathf.Min(t * 2f, (duration - t) * 2f));
                samples[i] = (pad + arp) * loopEnvelope;
            }
            AudioClip clip = AudioClip.Create("Synaptrace / The sleeping network (original)", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            AudioClip[] clips = { ambientClip, checkpointClip, relayClip, pickupClip, uiClip, completionClip,
                jumpClip, phaseClip, scatterClip, boltClip, reloadClip, downClip };
            foreach (AudioClip clip in clips) if (clip != null) Destroy(clip);
        }
    }
}
