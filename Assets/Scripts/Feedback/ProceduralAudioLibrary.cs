using UnityEngine;

namespace BasketballGameExam.Feedback
{
    public static class ProceduralAudioLibrary
    {
        private const int SampleRate = 22050;

        public static AudioClip CreateThrowWhoosh()
        {
            return BuildClip("ThrowWhoosh", 0.16f, t =>
            {
                var normalized = t / 0.16f;
                var tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(300f, 120f, normalized) * t);
                var hiss = (Mathf.PerlinNoise(t * 120f, 0.25f) * 2f) - 1f;
                var envelope = 1f - normalized;
                return ((tone * 0.35f) + (hiss * 0.18f)) * envelope * envelope;
            });
        }

        public static AudioClip CreateBounceThump()
        {
            return BuildClip("BounceThump", 0.22f, t =>
            {
                var normalized = t / 0.22f;
                var body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 55f, normalized) * t);
                var knock = Mathf.Sin(2f * Mathf.PI * 48f * t);
                var envelope = Mathf.Exp(-10f * normalized);
                return ((body * 0.65f) + (knock * 0.25f)) * envelope;
            });
        }

        public static AudioClip CreateMetalClang()
        {
            return BuildClip("MetalClang", 0.26f, t =>
            {
                var normalized = t / 0.26f;
                var toneA = Mathf.Sin(2f * Mathf.PI * 760f * t);
                var toneB = Mathf.Sin(2f * Mathf.PI * 1090f * t);
                var toneC = Mathf.Sin(2f * Mathf.PI * 1450f * t);
                var envelope = Mathf.Exp(-12f * normalized);
                return ((toneA * 0.35f) + (toneB * 0.28f) + (toneC * 0.18f)) * envelope;
            });
        }

        public static AudioClip CreateScoreChime()
        {
            return BuildClip("ScoreChime", 0.42f, t =>
            {
                var note1 = Bell(t, 0f, 0.14f, 523.25f);
                var note2 = Bell(t, 0.1f, 0.14f, 659.25f);
                var note3 = Bell(t, 0.2f, 0.18f, 783.99f);
                return note1 + note2 + note3;
            });
        }

        public static AudioClip CreateCrowdCheer()
        {
            return BuildClip("CrowdCheer", 0.95f, t =>
            {
                var normalized = t / 0.95f;
                var noise = (Mathf.PerlinNoise(t * 90f, t * 15f) * 2f) - 1f;
                var lowRoar = Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.15f;
                var envelope = Mathf.Sin(Mathf.Clamp01(normalized) * Mathf.PI);
                return ((noise * 0.28f) + lowRoar) * envelope;
            });
        }

        public static AudioClip CreateHeatSting()
        {
            return BuildClip("HeatSting", 0.3f, t =>
            {
                var normalized = t / 0.3f;
                var sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 680f, normalized) * t);
                var harmony = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(240f, 520f, normalized) * t);
                var envelope = Mathf.Exp(-5f * normalized);
                return ((sweep * 0.45f) + (harmony * 0.2f)) * envelope;
            });
        }

        private static AudioClip BuildClip(string clipName, float duration, System.Func<float, float> sampler)
        {
            var sampleCount = Mathf.CeilToInt(duration * SampleRate);
            var samples = new float[sampleCount];

            for (var i = 0; i < sampleCount; i++)
            {
                var t = i / (float)SampleRate;
                samples[i] = Mathf.Clamp(sampler(t), -1f, 1f);
            }

            var clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Bell(float time, float startTime, float duration, float frequency)
        {
            if (time < startTime || time > startTime + duration)
            {
                return 0f;
            }

            var localTime = time - startTime;
            var normalized = localTime / duration;
            var envelope = Mathf.Exp(-6f * normalized);
            return Mathf.Sin(2f * Mathf.PI * frequency * localTime) * envelope * 0.45f;
        }
    }
}
