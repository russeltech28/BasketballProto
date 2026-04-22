using UnityEngine;

namespace BasketballGameExam.Core
{
    public interface IShotForceCalculator
    {
        ShotPlan CreateShotPlan(Vector3 origin, Camera aimCamera, float charge01);
    }
}
