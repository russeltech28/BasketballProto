using System;
using System.Collections.Generic;
using BasketballGameExam.Core;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class HoopScoreTrigger : MonoBehaviour
    {
        [SerializeField] private Transform rimCenter;
        [SerializeField] private ParticleSystem scoreBurst;
        [SerializeField] private float downwardVelocityThreshold = -0.05f;
        [SerializeField] private float centeredShotRadius = 0.14f;
        [SerializeField] private float armingHeightAboveRim = 0.08f;
        [SerializeField] private float scoringDepthBelowRim = 0.12f;

        private readonly HashSet<int> armedBallIds = new HashSet<int>();

        public event Action<ShotResult> Scored;

        private void OnTriggerEnter(Collider other)
        {
            var ball = GetEligibleBall(other);
            if (ball == null)
            {
                return;
            }

            TryArmBall(ball);
        }

        private void OnTriggerStay(Collider other)
        {
            var ball = GetEligibleBall(other);
            if (ball == null)
            {
                return;
            }

            var ballId = ball.GetInstanceID();
            if (!armedBallIds.Contains(ballId))
            {
                TryArmBall(ball);
                if (!armedBallIds.Contains(ballId))
                {
                    return;
                }
            }

            if (ball.Body.linearVelocity.y > downwardVelocityThreshold)
            {
                return;
            }

            if (!IsCenteredEnough(ball.transform.position))
            {
                return;
            }

            var scoringPlaneHeight = rimCenter.position.y - scoringDepthBelowRim;
            var crossedScoringPlane = ball.PreviousPhysicsPosition.y > scoringPlaneHeight
                && ball.transform.position.y <= scoringPlaneHeight;

            if (!crossedScoringPlane)
            {
                return;
            }

            var isSwish = !ball.Telemetry.HasTouchedRim && !ball.Telemetry.HasTouchedBackboard;
            var isBankShot = ball.Telemetry.HasTouchedBackboard;
            var isTrickShot = ball.Telemetry.LaunchedFromTrickZone;

            var points = 2;
            if (isSwish)
            {
                points += 1;
            }

            if (isBankShot)
            {
                points += 1;
            }

            if (isTrickShot)
            {
                points += 1;
            }

            var callout = isSwish ? "SWISH" : isBankShot ? "BANK" : "BUCKET";
            if (isTrickShot)
            {
                callout = $"{callout} TRICK";
            }

            var result = new ShotResult(points, callout, isSwish, isBankShot, isTrickShot);
            ball.MarkScored(result);
            armedBallIds.Remove(ballId);

            if (scoreBurst != null)
            {
                scoreBurst.Clear(true);
                scoreBurst.Play(true);
            }

            Scored?.Invoke(result);
        }

        private void OnTriggerExit(Collider other)
        {
            var ball = other.GetComponentInParent<Basketball>();
            if (ball == null)
            {
                return;
            }

            armedBallIds.Remove(ball.GetInstanceID());
        }

        private Basketball GetEligibleBall(Collider other)
        {
            var ball = other.GetComponentInParent<Basketball>();
            if (ball == null || !ball.HasActiveShot || ball.HasScoredCurrentShot)
            {
                return null;
            }

            return ball;
        }

        private void TryArmBall(Basketball ball)
        {
            var armingPlaneHeight = rimCenter.position.y + armingHeightAboveRim;
            var passedAboveRim = ball.PreviousPhysicsPosition.y >= armingPlaneHeight
                || ball.transform.position.y >= armingPlaneHeight;

            if (!passedAboveRim)
            {
                return;
            }

            if (!IsCenteredEnough(ball.PreviousPhysicsPosition) && !IsCenteredEnough(ball.transform.position))
            {
                return;
            }

            armedBallIds.Add(ball.GetInstanceID());
        }

        private bool IsCenteredEnough(Vector3 position)
        {
            var flattenedOffset = position - rimCenter.position;
            flattenedOffset.y = 0f;
            return flattenedOffset.sqrMagnitude <= centeredShotRadius * centeredShotRadius;
        }
    }
}
