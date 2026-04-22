using BasketballGameExam.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace BasketballGameExam.UI
{
    public sealed class HudPresenter : MonoBehaviour
    {
        [SerializeField] private GameSessionController gameSession;
        [SerializeField] private PlayerBallController playerBallController;
        [SerializeField] private TrickShotZone trickShotZone;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text bannerText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text streakText;
        [SerializeField] private Text heatText;
        [SerializeField] private Image chargeFill;
        [SerializeField] private RectTransform scorePunchTarget;

        private float scorePunchAmount;

        private void OnEnable()
        {
            if (gameSession != null)
            {
                gameSession.ScoreChanged += HandleScoreChanged;
            }
        }

        private void OnDisable()
        {
            if (gameSession != null)
            {
                gameSession.ScoreChanged -= HandleScoreChanged;
            }
        }

        private void Update()
        {
            if (gameSession != null)
            {
                scoreText.text = $"SCORE\n{gameSession.Score:000}";
                timerText.text = gameSession.TimeRemaining.ToString("00.0");
                streakText.text = gameSession.Streak > 1 ? $"STREAK x{gameSession.Streak}" : "SWISH +1  |  TRICK +1";

                if (gameSession.IsHeatActive)
                {
                    heatText.text = $"HEAT {gameSession.HeatRemaining:0.0}";
                }
                else
                {
                    heatText.text = trickShotZone != null && trickShotZone.IsPlayerInside
                        ? "TRICK SPOT LIVE"
                        : "3 IN A ROW = HEAT";
                }

                var showBanner = !string.IsNullOrWhiteSpace(gameSession.ActiveBanner)
                    && (float.IsPositiveInfinity(gameSession.BannerExpiresAt) || Time.unscaledTime <= gameSession.BannerExpiresAt);

                bannerText.text = showBanner
                    ? gameSession.ActiveBanner
                    : gameSession.IsRoundActive
                        ? "MAKE SHOTS. SWISHES ADD MORE TIME."
                        : string.Empty;
            }

            if (playerBallController != null)
            {
                promptText.text = playerBallController.CurrentPrompt;

                if (chargeFill != null)
                {
                    var charge = playerBallController.CurrentCharge01;
                    chargeFill.fillAmount = charge;
                    chargeFill.color = Color.Lerp(
                        new Color(1f, 0.75f, 0.2f, 1f),
                        new Color(1f, 0.2f, 0.1f, 1f),
                        charge);
                }
            }

            scorePunchAmount = Mathf.MoveTowards(scorePunchAmount, 0f, Time.unscaledDeltaTime * 2.8f);
            if (scorePunchTarget != null)
            {
                scorePunchTarget.localScale = Vector3.one * (1f + (scorePunchAmount * 0.16f));
            }
        }

        private void HandleScoreChanged(int newScore)
        {
            scorePunchAmount = 1f;
        }
    }
}
