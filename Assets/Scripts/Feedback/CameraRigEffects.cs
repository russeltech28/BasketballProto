using UnityEngine;

namespace BasketballGameExam.Feedback
{
    public sealed class CameraRigEffects : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float chargeFieldOfViewBoost = 7f;
        [SerializeField] private float movementBobAmplitude = 0.035f;
        [SerializeField] private float movementBobFrequency = 7.5f;
        [SerializeField] private float movementRoll = 1.6f;
        [SerializeField] private float chargePullback = 0.06f;
        [SerializeField] private float throwKickDegrees = 4.2f;
        [SerializeField] private float throwKickDamping = 9f;
        [SerializeField] private float scoreKickBackDistance = 0.075f;
        [SerializeField] private float scoreKickUpDistance = 0.03f;
        [SerializeField] private float scoreKickPitchDegrees = 3.4f;
        [SerializeField] private float scoreKickDamping = 7.5f;
        [SerializeField] private float scoreShakeFrequency = 30f;
        [SerializeField] private float scoreShakePositionScale = 0.018f;
        [SerializeField] private float scoreShakeRotationScale = 2.2f;
        [SerializeField] private float cameraSharpness = 12f;
        [SerializeField] private float shakePositionScale = 0.03f;
        [SerializeField] private float shakeRotationScale = 1.7f;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation;
        private float baseFieldOfView;
        private float moveAmount;
        private float chargeAmount;
        private float throwKick;
        private float scoreKick;
        private float shakeAmplitude;
        private float shakeTimeRemaining;
        private float scoreShakeAmplitude;
        private float scoreShakeTimeRemaining;

        public void SetMoveAmount(float normalizedMoveAmount)
        {
            moveAmount = Mathf.Clamp01(normalizedMoveAmount);
        }

        public void SetCharge(float normalizedCharge)
        {
            chargeAmount = Mathf.Clamp01(normalizedCharge);
        }

        public void PlayThrowKick(float normalizedStrength)
        {
            throwKick = Mathf.Max(throwKick, normalizedStrength);
        }

        public void PlayScoreImpact(bool isBigMoment)
        {
            var kickStrength = isBigMoment ? 1f : 0.72f;
            var shakeStrength = isBigMoment ? 1.1f : 0.8f;
            var shakeDuration = isBigMoment ? 0.24f : 0.18f;

            scoreKick = Mathf.Clamp01(scoreKick + kickStrength);
            scoreShakeAmplitude = Mathf.Clamp(scoreShakeAmplitude + shakeStrength, 0f, 1.6f);
            scoreShakeTimeRemaining = Mathf.Max(scoreShakeTimeRemaining, shakeDuration);
        }

        public void AddImpulse(float amplitude, float duration)
        {
            shakeAmplitude = Mathf.Clamp(shakeAmplitude + amplitude, 0f, 1.35f);
            shakeTimeRemaining = Mathf.Max(shakeTimeRemaining, duration);
        }

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }

            baseLocalPosition = transform.localPosition;
            baseLocalRotation = transform.localRotation;
            baseFieldOfView = targetCamera != null ? targetCamera.fieldOfView : 70f;
        }

        private void LateUpdate()
        {
            var dt = Time.unscaledDeltaTime;
            throwKick = Mathf.MoveTowards(throwKick, 0f, throwKickDamping * dt);
            scoreKick = Mathf.MoveTowards(scoreKick, 0f, scoreKickDamping * dt);

            if (shakeTimeRemaining > 0f)
            {
                shakeTimeRemaining = Mathf.Max(0f, shakeTimeRemaining - dt);

                if (shakeTimeRemaining <= 0f)
                {
                    shakeAmplitude = 0f;
                }
            }

            if (scoreShakeTimeRemaining > 0f)
            {
                scoreShakeTimeRemaining = Mathf.Max(0f, scoreShakeTimeRemaining - dt);
                if (scoreShakeTimeRemaining <= 0f)
                {
                    scoreShakeAmplitude = 0f;
                }
            }

            var bobTime = Time.unscaledTime * movementBobFrequency;
            var bobOffset = Mathf.Sin(bobTime) * movementBobAmplitude * moveAmount;
            var rollOffset = Mathf.Sin(bobTime * 0.5f) * movementRoll * moveAmount;

            var shakeEnvelope = shakeAmplitude * Mathf.Clamp01(shakeTimeRemaining * 5f);
            var noiseTime = Time.unscaledTime * 30f;
            var shakeX = ((Mathf.PerlinNoise(noiseTime, 0f) * 2f) - 1f) * shakeEnvelope;
            var shakeY = ((Mathf.PerlinNoise(0f, noiseTime) * 2f) - 1f) * shakeEnvelope;

            var scoreEnvelope = scoreShakeAmplitude * Mathf.Clamp01(scoreShakeTimeRemaining * 5f);
            var scoreShakeTime = Time.unscaledTime * scoreShakeFrequency;
            var scoreShakeX = Mathf.Sin(scoreShakeTime * 1.17f) * scoreEnvelope;
            var scoreShakeY = Mathf.Sin(scoreShakeTime * 0.93f + 0.8f) * scoreEnvelope;

            var desiredPosition = baseLocalPosition
                + new Vector3(0f, bobOffset, 0f)
                - (Vector3.forward * (chargeAmount * chargePullback))
                - (Vector3.forward * (scoreKick * scoreKickBackDistance))
                + (Vector3.up * (scoreKick * scoreKickUpDistance))
                + new Vector3(shakeX, shakeY, 0f) * shakePositionScale
                + new Vector3(scoreShakeX, scoreShakeY, 0f) * scoreShakePositionScale;

            var desiredRotation = baseLocalRotation
                * Quaternion.Euler((-throwKick * throwKickDegrees) - (scoreKick * scoreKickPitchDegrees) + (shakeY * shakeRotationScale)
                     + (scoreShakeY * scoreShakeRotationScale), scoreShakeX * 0.4f, rollOffset
                     + (shakeX * -shakeRotationScale) + (scoreShakeX * -scoreShakeRotationScale));

            var blend = 1f - Mathf.Exp(-cameraSharpness * dt);
            transform.localPosition = Vector3.Lerp(transform.localPosition, desiredPosition, blend);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, desiredRotation, blend);

            if (targetCamera != null)
            {
                var targetFov = baseFieldOfView + (chargeAmount * chargeFieldOfViewBoost) + (throwKick * 2.5f) + (scoreKick * 1.4f);
                targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, targetFov, blend);
            }
        }
    }
}
