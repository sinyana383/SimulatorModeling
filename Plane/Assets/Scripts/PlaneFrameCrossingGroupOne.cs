using UnityEngine;

// Пересечение плоскости рамки: «сторона» самолёта s = (p − p_рамки) · forward_рамки.
// Знак сменился с − на + (пролетели в нужную сторону) и сбоку от центра рамки не дальше radius — значит,
// самолёт прошёл рядом с рамкой. Если при этом проём не засчитал пролёт — это промах (для счёта)
public struct PlaneFrameCrossingGroupOne
{
    private float _previousSide;
    private bool _hasPrevious;

    public void Reset() => _hasPrevious = false;

    public bool Crossed(Transform frame, Vector3 position, float radius)
    {
        Vector3 offset = position - frame.position;
        float side = Vector3.Dot(offset, frame.forward);
        bool crossed = _hasPrevious && _previousSide < 0f && side >= 0f
                       && (offset - frame.forward * side).magnitude <= radius;
        _previousSide = side;
        _hasPrevious = true;
        return crossed;
    }
}
