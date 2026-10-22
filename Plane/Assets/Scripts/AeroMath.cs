using UnityEngine;

public static class AeroMath
{
    public const float AirDensity = 1.225f;
    private const float PostStallRange = 10f * Mathf.Deg2Rad;
    private const float PostStallLift = 0.4f;

    public static float AngleOfAttack(Vector3 localVelocity)
    {
        return Mathf.Atan2(-localVelocity.y, localVelocity.z);
    }

    public static float LiftCoefficient(float alpha, float slope, float stallAngle, out float stallDepth)
    {
        float abs = Mathf.Abs(alpha);
        float sign = Mathf.Sign(alpha);
        float clMax = slope * stallAngle;

        if (abs <= stallAngle)
        {
            stallDepth = 0f;
            return slope * alpha;
        }
        
        stallDepth = Mathf.Clamp01((abs - stallAngle) / PostStallRange);
        if (abs <= stallAngle + PostStallRange)
        {
            return sign * clMax * Mathf.Lerp(1f, PostStallLift, stallDepth);
        }

        float fade = Mathf.Clamp01(1f - (abs - stallAngle - PostStallRange) / (60f * Mathf.Deg2Rad));
        return sign * clMax * PostStallLift * fade;
    }

    public static float DragCoefficient(float cd0, float induceFactor, float cl, float alpha, float stallDepth)
    {
        float sin = Mathf.Sin(alpha);
        return cd0 + induceFactor * cl * cl + 1.2f * sin * sin * stallDepth;
    }

    // скоростной напор
    public static float DynamicPressure(float speed)
    {
        return 0.5f * AirDensity * speed * speed;
    }
}
