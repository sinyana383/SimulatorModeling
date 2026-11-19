using UnityEngine;

// Видимые рули — только картинка. Физику руля считает AeroSurface: отклонение δ ∈ [−1, 1] добавляет
// к углу атаки поверхности δ · authority. Здесь щиток у задней кромки просто поворачивается на δ · 25°.
// Знак −1: положительное δ (больше подъёмной силы) уводит заднюю кромку против нормали профиля —
// у руля высоты вниз, у руля направления (нормаль киля смотрит влево) вправо.
// Висит на объекте ControlSurfaces; галочка «Рули» включает и выключает этот объект целиком
public class PlaneControlSurfaceVisualGroupOne : MonoBehaviour
{
    [SerializeField] private AeroSurfaceGroupOne[] _surfaces;   // руль высоты, руль направления, левое и правое крыло
    [SerializeField] private Transform[] _hinges;               // шарниры щитков в том же порядке
    [SerializeField] private float _maxAngle = 25f;

    private void LateUpdate()
    {
        for (int i = 0; i < _hinges.Length; i++)
        {
            // Руль направления вращается вокруг вертикали, остальные — вокруг оси размаха
            Vector3 axis = i == 1 ? Vector3.up : Vector3.right;
            _hinges[i].localRotation = Quaternion.AngleAxis(-_maxAngle * _surfaces[i].Deflection, axis);
        }
    }
}
