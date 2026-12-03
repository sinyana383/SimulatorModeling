using UnityEngine;

// Видимые рули — только картинка. Физику руля считает AeroSurface: отклонение δ ∈ [−1, 1] добавляет
// к углу атаки поверхности δ · authority. Здесь кость рулевой поверхности модели просто поворачивается на δ · 25°
// вокруг своего шарнира (начало кости):
//   руль высоты (Elevator) и элероны (AileronLeft/Right) — вокруг оси размаха самолёта (right),
//   руль направления (Rudder) — вокруг вертикали самолёта (up).
// Знак −1: положительное δ (больше подъёмной силы) уводит заднюю кромку вниз / вправо.
// Висит на объекте ControlSurfaces; галочка «Рули» включает и выключает этот объект целиком
public class PlaneControlSurfaceVisualGroupOne : MonoBehaviour
{
    [SerializeField] private Transform _plane;                  // корень самолёта (его оси right/up)
    [SerializeField] private AeroSurfaceGroupOne[] _surfaces;   // руль высоты, руль направления, левое и правое крыло
    [SerializeField] private Transform[] _hinges;               // кости модели в том же порядке
    [SerializeField] private float _maxAngle = 25f;

    private Quaternion[] _rest;   // поворот каждой кости в покое (относительно родителя)

    private void Awake()
    {
        _rest = new Quaternion[_hinges.Length];
        for (int i = 0; i < _hinges.Length; i++) _rest[i] = _hinges[i].localRotation;
    }

    private void LateUpdate()
    {
        for (int i = 0; i < _hinges.Length; i++)
        {
            Vector3 axis = i == 1 ? _plane.up : _plane.right;
            Quaternion turn = Quaternion.AngleAxis(-_maxAngle * _surfaces[i].Deflection, axis);
            // Поворот в мировых осях поверх позы покоя
            _hinges[i].rotation = turn * (_hinges[i].parent.rotation * _rest[i]);
        }
    }

    // Галочку «Рули» сняли — вернуть поверхности в нейтраль
    private void OnDisable()
    {
        if (_rest == null) return;
        for (int i = 0; i < _hinges.Length; i++) _hinges[i].localRotation = _rest[i];
    }
}
