using BasketballGameExam.Core;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class ArcShotForceCalculator : MonoBehaviour, IShotForceCalculator
    {
        [SerializeField] private Transform primaryTarget;
        [SerializeField] private LayerMask targetingMask = ~0;
        [SerializeField] private float maxRayDistance = 28f;
        [SerializeField] private float defaultAimDistanceNear = 12f;
        [SerializeField] private float defaultAimDistanceFar = 18f;
        [SerializeField] private float aimAssistRadius = 2.6f;
        [SerializeField] private float aimAssistStrength = 0.72f;
        [SerializeField] private float minArcHeight = 2.25f;
        [SerializeField] private float maxArcHeight = 4.1f;
        [SerializeField] private float distanceArcBoost = 0.13f;
        [SerializeField] private float fallbackMinSpeed = 7.5f;
        [SerializeField] private float fallbackMaxSpeed = 16f;

        public ShotPlan CreateShotPlan(Vector3 origin, Camera aimCamera, float charge01)
        {
            var aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var rawTarget = aimRay.origin + aimRay.direction * Mathf.Lerp(defaultAimDistanceNear, defaultAimDistanceFar, charge01);
            var preserveBankShot = false;

            if (Physics.Raycast(aimRay, out var hit, maxRayDistance, targetingMask, QueryTriggerInteraction.Ignore))
            {
                rawTarget = hit.point;
                var surface = hit.collider.GetComponentInParent<ImpactSurface>();
                preserveBankShot = surface != null && surface.SurfaceType == ImpactSurfaceType.Backboard;
            }

            var resolvedTarget = rawTarget;
            var usedAimAssist = false;

            if (primaryTarget != null && !preserveBankShot)
            {
                var assistMetric = Mathf.Min(DistancePointToRay(primaryTarget.position, aimRay), Vector3.Distance(rawTarget, primaryTarget.position));

                if (assistMetric < aimAssistRadius)
                {
                    var assist01 = 1f - Mathf.InverseLerp(aimAssistRadius, 0f, assistMetric);
                    assist01 = assist01 * assist01 * aimAssistStrength;
                    resolvedTarget = Vector3.Lerp(rawTarget, primaryTarget.position, assist01);
                    usedAimAssist = assist01 > 0.05f;
                }
            }

            var gravityMagnitude = Mathf.Abs(Physics.gravity.y);
            var apexHeight = Mathf.Max(origin.y, resolvedTarget.y) + Mathf.Lerp(minArcHeight, maxArcHeight, charge01) + Vector3.Distance(origin, resolvedTarget) * distanceArcBoost;

            if (!TrajectoryUtility.TryCalculateVelocityByApex(origin, resolvedTarget, apexHeight, gravityMagnitude, out var velocity))
            {
                velocity = (aimRay.direction + Vector3.up * Mathf.Lerp(0.18f, 0.36f, charge01)).normalized * Mathf.Lerp(fallbackMinSpeed, fallbackMaxSpeed, charge01);
            }

            return new ShotPlan(velocity, resolvedTarget, usedAimAssist, apexHeight);
        }

        private static float DistancePointToRay(Vector3 point, Ray ray)
        {
            return Vector3.Cross(ray.direction, point - ray.origin).magnitude;
        }
    }
}
