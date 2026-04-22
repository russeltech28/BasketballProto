using BasketballGameExam.Core;
using BasketballGameExam.Feedback;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class PlayerBallController : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform holdAnchor;
        [SerializeField] private ArcShotForceCalculator shotForceCalculator;
        [SerializeField] private TrickShotZone trickShotZone;
        [SerializeField] private CameraRigEffects cameraRigEffects;
        [SerializeField] private BallRespawnController ballRespawnController;
        [SerializeField] private LayerMask pickupMask = ~0;
        [SerializeField] private float pickupRange = 4.5f;
        [SerializeField] private float sphereCastRadius = 0.35f;
        [SerializeField] private float maxChargeSeconds = 0.95f;
        [SerializeField] private float minimumReleaseCharge = 0.08f;
        [SerializeField] private float holdPullback = 0.32f;
        [SerializeField] private float holdSideOffset = 0.1f;
        [SerializeField] private float holdDownOffset = 0.08f;
        [SerializeField] private float backspinStrength = 18f;
        [SerializeField] private AnimationCurve chargeCurve = null;

        private Basketball heldBall;
        private float chargeTimer;
        private bool isCharging;

        public float CurrentCharge01 { get; private set; }
        public bool HasBallInHand => heldBall != null;
        public string CurrentPrompt { get; private set; }

        private void Awake()
        {
            if (chargeCurve == null || chargeCurve.length == 0)
            {
                chargeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R) && ballRespawnController != null)
            {
                ballRespawnController.ForceRespawn();
            }

            if (heldBall != null)
            {
                UpdateHeldBallPose();
                UpdateChargeState();
                CurrentPrompt = "HOLD LMB TO SHOOT  |  R RESET BALL";
                return;
            }

            cameraRigEffects?.SetCharge(0f);
            CurrentCharge01 = 0f;
            isCharging = false;

            var candidate = FindPickupCandidate();
            CurrentPrompt = candidate != null ? "PRESS E TO PICK UP" : "WASD MOVE  |  E PICK UP  |  HOLD LMB TO SHOOT";

            if (candidate != null && Input.GetKeyDown(KeyCode.E))
            {
                heldBall = candidate;
                heldBall.Pickup();
            }
        }

        private Basketball FindPickupCandidate()
        {
            var aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (Physics.SphereCast(aimRay, sphereCastRadius, out var hit, pickupRange, pickupMask, QueryTriggerInteraction.Ignore))
            {
                var directHitBall = hit.collider.GetComponentInParent<Basketball>();

                if (directHitBall != null && !directHitBall.IsHeld)
                {
                    return directHitBall;
                }
            }

            var overlapCenter = aimCamera.transform.position + aimCamera.transform.forward * (pickupRange * 0.65f);
            var nearbyColliders = Physics.OverlapSphere(overlapCenter, 1.2f, pickupMask, QueryTriggerInteraction.Ignore);
            Basketball closestBall = null;
            var closestDistance = float.MaxValue;

            foreach (var nearbyCollider in nearbyColliders)
            {
                var ball = nearbyCollider.GetComponentInParent<Basketball>();
                if (ball == null || ball.IsHeld)
                {
                    continue;
                }

                var distance = Vector3.Distance(aimCamera.transform.position, ball.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestBall = ball;
                }
            }

            return closestBall;
        }

        private void UpdateHeldBallPose()
        {
            float chargeOffset = isCharging ? CurrentCharge01 : 0f;
            Vector3 targetPosition = holdAnchor.position + aimCamera.transform.right * holdSideOffset - aimCamera.transform.up * holdDownOffset - aimCamera.transform.forward * (holdPullback * chargeOffset);
            
            Quaternion targetRotation = aimCamera.transform.rotation * Quaternion.Euler(26f + (chargeOffset * 12f), -48f - (chargeOffset * 16f), 100f);

            heldBall.UpdateHeldPose(targetPosition, targetRotation, Time.deltaTime);
            cameraRigEffects?.SetCharge(chargeOffset);
        }

        private void UpdateChargeState()
        {
            if (Input.GetMouseButtonDown(0))
            {
                isCharging = true;
                chargeTimer = 0f;
            }

            if (isCharging && Input.GetMouseButton(0))
            {
                chargeTimer = Mathf.Min(maxChargeSeconds, chargeTimer + Time.deltaTime);
                var rawCharge = Mathf.Clamp01(chargeTimer / maxChargeSeconds);
                CurrentCharge01 = chargeCurve.Evaluate(rawCharge);
            }

            if (isCharging && Input.GetMouseButtonUp(0))
            {
                ReleaseShot();
            }
        }

        private void ReleaseShot()
        {
            if (heldBall == null)
            {
                return;
            }

            var releaseCharge = Mathf.Max(minimumReleaseCharge, CurrentCharge01);
            var shotPlan = shotForceCalculator.CreateShotPlan(holdAnchor.position, aimCamera, releaseCharge);
            var backspin = aimCamera.transform.right * -Mathf.Lerp(8f, backspinStrength, releaseCharge);

            heldBall.Throw(shotPlan.Velocity, backspin, trickShotZone != null && trickShotZone.IsPlayerInside, releaseCharge);
            cameraRigEffects?.PlayThrowKick(releaseCharge);

            heldBall = null;
            chargeTimer = 0f;
            CurrentCharge01 = 0f;
            isCharging = false;
        }
    }
}
