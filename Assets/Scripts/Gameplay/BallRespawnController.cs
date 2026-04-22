using System;
using BasketballGameExam.Core;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class BallRespawnController : MonoBehaviour
    {
        [SerializeField] private Basketball ball;
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private float scoredRespawnDelay = 1.15f;
        [SerializeField] private float settledRespawnDelay = 0.8f;
        [SerializeField] private float maxShotLifetime = 6.5f;
        [SerializeField] private float outOfBoundsHeight = -2f;
        [SerializeField] private float settledSpeedThreshold = 0.55f;
        [SerializeField] private float maxBallDistance = 36f;

        private bool respawnQueued;
        private bool queuedShotWasScore;
        private float queuedRespawnTime;

        public event Action<bool> ShotExpired;

        private void OnEnable()
        {
            if (ball != null)
            {
                ball.Scored += HandleBallScored;
            }
        }

        private void OnDisable()
        {
            if (ball != null)
            {
                ball.Scored -= HandleBallScored;
            }
        }

        private void Update()
        {
            if (ball == null || respawnPoint == null)
            {
                return;
            }

            if (respawnQueued && Time.time >= queuedRespawnTime)
            {
                CompleteRespawn();
                return;
            }

            if (!ball.HasActiveShot || ball.IsHeld || respawnQueued)
            {
                return;
            }

            if (ball.transform.position.y < outOfBoundsHeight
                || Vector3.Distance(ball.transform.position, respawnPoint.position) > maxBallDistance)
            {
                QueueRespawn(false, 0.1f);
                return;
            }

            if (ball.TimeSinceLaunch > maxShotLifetime)
            {
                QueueRespawn(false, 0.25f);
                return;
            }

            var settledSpeedSqr = settledSpeedThreshold * settledSpeedThreshold;
            var isSettled = ball.TimeSinceLaunch > 1.35f
                && (ball.IsSleeping || (ball.Telemetry.HasTouchedGround && ball.Body.linearVelocity.sqrMagnitude < settledSpeedSqr));

            if (isSettled)
            {
                QueueRespawn(false, settledRespawnDelay);
            }
        }

        public void ForceRespawn()
        {
            queuedShotWasScore = queuedShotWasScore || ball.HasScoredCurrentShot;
            respawnQueued = false;
            CompleteRespawn();
        }

        private void HandleBallScored(ShotResult result)
        {
            QueueRespawn(true, scoredRespawnDelay);
        }

        private void QueueRespawn(bool shotWasScore, float delay)
        {
            if (respawnQueued && queuedShotWasScore)
            {
                return;
            }

            respawnQueued = true;
            queuedShotWasScore = shotWasScore;
            queuedRespawnTime = Time.time + delay;
        }

        private void CompleteRespawn()
        {
            if (ball == null || respawnPoint == null)
            {
                return;
            }

            var hadMeaningfulShot = ball.HasBeenThrown || ball.HasScoredCurrentShot || queuedShotWasScore;
            var shotWasScore = queuedShotWasScore || ball.HasScoredCurrentShot;

            respawnQueued = false;
            queuedShotWasScore = false;

            ball.ResetToSpawn(respawnPoint);

            if (hadMeaningfulShot)
            {
                ShotExpired?.Invoke(shotWasScore);
            }
        }
    }
}
