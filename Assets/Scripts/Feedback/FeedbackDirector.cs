using System.Collections;
using BasketballGameExam.Core;
using BasketballGameExam.Gameplay;
using UnityEngine;

namespace BasketballGameExam.Feedback
{
    public sealed class FeedbackDirector : MonoBehaviour
    {
        [SerializeField] private Basketball basketball;
        [SerializeField] private GameSessionController gameSession;
        [SerializeField] private CameraRigEffects cameraRigEffects;
        [SerializeField] private AudioSource primarySource;
        [SerializeField] private AudioSource impactSource;
        [SerializeField] private AudioSource crowdSource;

        private AudioClip throwWhooshClip;
        private AudioClip bounceThumpClip;
        private AudioClip metalClangClip;
        private AudioClip scoreChimeClip;
        private AudioClip crowdCheerClip;
        private AudioClip heatStingClip;
        private float defaultFixedDeltaTime;
        private Coroutine swishSlowMotionRoutine;

        private void Awake()
        {
            throwWhooshClip = ProceduralAudioLibrary.CreateThrowWhoosh();
            bounceThumpClip = ProceduralAudioLibrary.CreateBounceThump();
            metalClangClip = ProceduralAudioLibrary.CreateMetalClang();
            scoreChimeClip = ProceduralAudioLibrary.CreateScoreChime();
            crowdCheerClip = ProceduralAudioLibrary.CreateCrowdCheer();
            heatStingClip = ProceduralAudioLibrary.CreateHeatSting();
            defaultFixedDeltaTime = Time.fixedDeltaTime;
        }

        private void OnEnable()
        {
            if (basketball != null)
            {
                basketball.Thrown += HandleThrown;
                basketball.Impacted += HandleImpacted;
                basketball.Scored += HandleScored;
            }

            if (gameSession != null)
            {
                gameSession.HeatStateChanged += HandleHeatStateChanged;
            }
        }

        private void OnDisable()
        {
            if (basketball != null)
            {
                basketball.Thrown -= HandleThrown;
                basketball.Impacted -= HandleImpacted;
                basketball.Scored -= HandleScored;
            }

            if (gameSession != null)
            {
                gameSession.HeatStateChanged -= HandleHeatStateChanged;
            }

            RestoreTimeScale();
        }

        private void HandleThrown(float releaseStrength01)
        {
            if (primarySource != null && throwWhooshClip != null)
            {
                primarySource.pitch = Mathf.Lerp(0.95f, 1.12f, releaseStrength01);
                primarySource.PlayOneShot(throwWhooshClip, Mathf.Lerp(0.2f, 0.42f, releaseStrength01));
            }

            cameraRigEffects?.PlayThrowKick(releaseStrength01);
        }

        private void HandleImpacted(ImpactSurfaceType surfaceType, float impactStrength)
        {
            if (impactSource == null)
            {
                return;
            }

            var normalizedImpact = Mathf.Clamp01(impactStrength / 12f);
            var clip = surfaceType == ImpactSurfaceType.Rim || surfaceType == ImpactSurfaceType.Backboard
                ? metalClangClip
                : bounceThumpClip;

            impactSource.pitch = surfaceType == ImpactSurfaceType.Rim
                ? Mathf.Lerp(1.05f, 1.35f, normalizedImpact)
                : Mathf.Lerp(0.85f, 1.08f, normalizedImpact);

            impactSource.PlayOneShot(clip, Mathf.Lerp(0.12f, 0.45f, normalizedImpact));

            var shakeStrength = surfaceType == ImpactSurfaceType.Rim
                ? Mathf.Lerp(0.1f, 0.5f, normalizedImpact)
                : Mathf.Lerp(0.05f, 0.18f, normalizedImpact);

            cameraRigEffects?.AddImpulse(shakeStrength, 0.09f);
        }

        private void HandleScored(ShotResult result)
        {
            var bigMoment = result.IsSwish || result.IsTrickShot;

            if (primarySource != null && scoreChimeClip != null)
            {
                primarySource.pitch = result.IsSwish ? 1.08f : 1f;
                primarySource.PlayOneShot(scoreChimeClip, result.IsSwish ? 0.55f : 0.45f);
            }

            if (crowdSource != null && crowdCheerClip != null)
            {
                crowdSource.pitch = result.IsSwish ? 1.05f : 0.96f;
                crowdSource.PlayOneShot(crowdCheerClip, result.IsSwish ? 0.68f : 0.52f);
            }

            cameraRigEffects?.PlayScoreImpact(bigMoment);
            cameraRigEffects?.AddImpulse(bigMoment ? 0.28f : 0.18f, bigMoment ? 0.2f : 0.14f);

            if (result.IsSwish)
            {
                if (swishSlowMotionRoutine != null)
                {
                    StopCoroutine(swishSlowMotionRoutine);
                    RestoreTimeScale();
                }

                swishSlowMotionRoutine = StartCoroutine(PlaySwishSlowMotion());
            }
        }

        private void HandleHeatStateChanged(bool isActive)
        {
            if (!isActive || primarySource == null || heatStingClip == null)
            {
                return;
            }

            primarySource.pitch = 1f;
            primarySource.PlayOneShot(heatStingClip, 0.38f);
            cameraRigEffects?.AddImpulse(0.22f, 0.16f);
        }

        private IEnumerator PlaySwishSlowMotion()
        {
            Time.timeScale = 0.35f;
            Time.fixedDeltaTime = defaultFixedDeltaTime * Time.timeScale;

            yield return new WaitForSecondsRealtime(0.12f);

            RestoreTimeScale();
            swishSlowMotionRoutine = null;
        }

        private void RestoreTimeScale()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = defaultFixedDeltaTime;
        }
    }
}
