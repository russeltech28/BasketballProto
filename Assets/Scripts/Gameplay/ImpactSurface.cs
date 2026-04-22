using BasketballGameExam.Core;
using UnityEngine;

namespace BasketballGameExam.Gameplay
{
    public sealed class ImpactSurface : MonoBehaviour
    {
        [field: SerializeField]
        public ImpactSurfaceType SurfaceType { get; private set; } = ImpactSurfaceType.Unknown;

        [field: SerializeField]
        [field: Range(0.25f, 2f)]
        public float FeedbackMultiplier { get; private set; } = 1f;
    }
}
