using System;
using BasketballGameExam.Core;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class GameSessionController : MonoBehaviour
    {
        [SerializeField] private HoopScoreTrigger scoreTrigger;
        [SerializeField] private BallRespawnController ballRespawnController;
        [SerializeField] private HoopMover hoopMover;
        [SerializeField] private float roundDuration = 60f;
        [SerializeField] private float heatDuration = 10f;
        [SerializeField] private int streakForHeat = 3;
        [SerializeField] private float bucketTimeBonus = 1f;
        [SerializeField] private float swishTimeBonus = 1.8f;

        private float heatEndsAt;

        public event Action<int> ScoreChanged;
        public event Action<string, float> BannerRaised;
        public event Action<bool> HeatStateChanged;

        public int Score { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool IsRoundActive { get; private set; }
        public bool IsHeatActive { get; private set; }
        public string ActiveBanner { get; private set; }
        public float BannerExpiresAt { get; private set; }
        public float HeatRemaining => IsHeatActive ? Mathf.Max(0f, heatEndsAt - Time.time) : 0f;

        private void OnEnable()
        {
            if (scoreTrigger != null)
            {
                scoreTrigger.Scored += HandleScored;
            }

            if (ballRespawnController != null)
            {
                ballRespawnController.ShotExpired += HandleShotExpired;
            }
        }

        private void OnDisable()
        {
            if (scoreTrigger != null)
            {
                scoreTrigger.Scored -= HandleScored;
            }

            if (ballRespawnController != null)
            {
                ballRespawnController.ShotExpired -= HandleShotExpired;
            }
        }

        private void Start()
        {
            RestartRound();
        }

        private void Update()
        {
            if (!IsRoundActive)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    RestartRound();
                }

                return;
            }

            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            if (TimeRemaining <= 0f)
            {
                EndRound();
                return;
            }

            if (IsHeatActive && Time.time >= heatEndsAt)
            {
                SetHeatState(false);
            }
        }

        public void RestartRound()
        {
            Score = 0;
            Streak = 0;
            BestStreak = 0;
            TimeRemaining = roundDuration;
            IsRoundActive = true;
            ActiveBanner = string.Empty;
            BannerExpiresAt = 0f;

            SetHeatState(false);
            ScoreChanged?.Invoke(Score);
            RaiseBanner("BEAT THE CLOCK", 1.2f);

            if (ballRespawnController != null)
            {
                ballRespawnController.ForceRespawn();
            }
        }

        private void HandleScored(ShotResult rawResult)
        {
            if (!IsRoundActive)
            {
                return;
            }

            var resolvedResult = IsHeatActive ? rawResult.WithBonus(1, "HEAT") : rawResult;

            Score += resolvedResult.Points;
            Streak += 1;
            BestStreak = Mathf.Max(BestStreak, Streak);
            TimeRemaining = Mathf.Min(roundDuration, TimeRemaining + (resolvedResult.IsSwish ? swishTimeBonus : bucketTimeBonus));

            ScoreChanged?.Invoke(Score);
            RaiseBanner($"+{resolvedResult.Points} {resolvedResult.Callout}", 1.2f);

            if (Streak >= streakForHeat)
            {
                SetHeatState(true);
            }
        }

        private void HandleShotExpired(bool shotWasScore)
        {
            if (!IsRoundActive || shotWasScore)
            {
                return;
            }

            if (Streak > 0)
            {
                RaiseBanner("STREAK BROKEN", 0.8f);
            }

            Streak = 0;
            SetHeatState(false);
        }

        private void EndRound()
        {
            IsRoundActive = false;
            SetHeatState(false);
            RaiseBanner($"TIME! FINAL {Score}  |  PRESS ENTER", 999f);
        }

        private void SetHeatState(bool isActive)
        {
            if (isActive)
            {
                heatEndsAt = Time.time + heatDuration;

                if (IsHeatActive)
                {
                    hoopMover?.SetHeatActive(true);
                    return;
                }

                IsHeatActive = true;
                hoopMover?.SetHeatActive(true);
                HeatStateChanged?.Invoke(true);
                RaiseBanner("HEAT CHECK  |  MOVING RIM", 1.5f);
                return;
            }

            if (!IsHeatActive)
            {
                hoopMover?.SetHeatActive(false);
                return;
            }

            IsHeatActive = false;
            hoopMover?.SetHeatActive(false);
            HeatStateChanged?.Invoke(false);
        }

        private void RaiseBanner(string message, float duration)
        {
            ActiveBanner = message;
            BannerExpiresAt = duration >= 999f ? float.PositiveInfinity : Time.unscaledTime + duration;
            BannerRaised?.Invoke(message, duration);
        }
    }
}
