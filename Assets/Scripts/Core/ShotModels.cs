using System;
using UnityEngine;

namespace BasketballGameExam.Core
{
    public enum ImpactSurfaceType
    {
        Unknown = 0,
        Floor = 1,
        Rim = 2,
        Backboard = 3,
        Wall = 4,
        BallRack = 5
    }

    public readonly struct ShotPlan
    {
        public ShotPlan(Vector3 velocity, Vector3 targetPoint, bool usedAimAssist, float apexHeight)
        {
            Velocity = velocity;
            TargetPoint = targetPoint;
            UsedAimAssist = usedAimAssist;
            ApexHeight = apexHeight;
        }

        public Vector3 Velocity { get; }
        public Vector3 TargetPoint { get; }
        public bool UsedAimAssist { get; }
        public float ApexHeight { get; }
    }

    public readonly struct ShotResult
    {
        public ShotResult(int points, string callout, bool isSwish, bool isBankShot, bool isTrickShot)
        {
            Points = points;
            Callout = callout;
            IsSwish = isSwish;
            IsBankShot = isBankShot;
            IsTrickShot = isTrickShot;
        }

        public int Points { get; }
        public string Callout { get; }
        public bool IsSwish { get; }
        public bool IsBankShot { get; }
        public bool IsTrickShot { get; }

        public ShotResult WithBonus(int bonusPoints, string bonusLabel)
        {
            var combinedLabel = string.IsNullOrWhiteSpace(bonusLabel)
                ? Callout
                : $"{Callout} {bonusLabel}".Trim();

            return new ShotResult(
                Points + bonusPoints,
                combinedLabel,
                IsSwish,
                IsBankShot,
                IsTrickShot);
        }
    }

    [Serializable]
    public sealed class ShotTelemetry
    {
        public bool HasTouchedRim { get; private set; }
        public bool HasTouchedBackboard { get; private set; }
        public bool HasTouchedGround { get; private set; }
        public bool LaunchedFromTrickZone { get; private set; }

        public void BeginNewShot(bool launchedFromTrickZone)
        {
            HasTouchedRim = false;
            HasTouchedBackboard = false;
            HasTouchedGround = false;
            LaunchedFromTrickZone = launchedFromTrickZone;
        }

        public void Clear()
        {
            BeginNewShot(false);
        }

        public void RecordSurface(ImpactSurfaceType surfaceType)
        {
            switch (surfaceType)
            {
                case ImpactSurfaceType.Rim:
                    HasTouchedRim = true;
                    break;
                case ImpactSurfaceType.Backboard:
                    HasTouchedBackboard = true;
                    break;
                case ImpactSurfaceType.Floor:
                    HasTouchedGround = true;
                    break;
            }
        }
    }

    public static class TrajectoryUtility
    {
        public static bool TryCalculateVelocityByApex(
            Vector3 startPoint,
            Vector3 endPoint,
            float apexHeight,
            float gravityMagnitude,
            out Vector3 velocity)
        {
            velocity = Vector3.zero;

            if (gravityMagnitude <= 0.001f)
            {
                return false;
            }

            var safeApex = Mathf.Max(apexHeight, startPoint.y + 0.25f, endPoint.y + 0.25f);
            var ascent = safeApex - startPoint.y;
            var descent = safeApex - endPoint.y;

            if (ascent <= 0f || descent < 0f)
            {
                return false;
            }

            var timeUp = Mathf.Sqrt(2f * ascent / gravityMagnitude);
            var timeDown = Mathf.Sqrt(2f * descent / gravityMagnitude);
            var totalTime = timeUp + timeDown;

            if (totalTime <= 0.001f)
            {
                return false;
            }

            var planarVelocity = new Vector3(
                endPoint.x - startPoint.x,
                0f,
                endPoint.z - startPoint.z) / totalTime;

            var verticalVelocity = gravityMagnitude * timeUp;
            velocity = planarVelocity + Vector3.up * verticalVelocity;
            return true;
        }
    }
}
