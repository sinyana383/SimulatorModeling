using UnityEngine;


public class PropellerSpin : MonoBehaviour
{
    [SerializeField] private DroneLift lift;
    // передний левый, передний правый, задний левый, задний правый
    [SerializeField] private Transform[] propellers = new Transform[4];
    [SerializeField, Min(0f)] private float hoverDegreesPerSecond = 1800f;

    private void Update()
    {
        if (lift == null) return;

        // типа быстрее будут крутиться, когда надо будет подниматься
        float throttle = lift.Acceleration / -Physics.gravity.y;
        float step = throttle * hoverDegreesPerSecond * Time.deltaTime;

        for (int i = 0; i < propellers.Length; i++)
        {
            if (propellers[i] == null) continue;
            // 0 (ПЛ) и 3 (ЗП) — по часовой, 1 (ПП) и 2 (ЗЛ) — противп
            float direction = i == 0 || i == 3 ? 1f : -1f;
            propellers[i].Rotate(Vector3.up, direction * step, Space.Self);
        }
    }
}
