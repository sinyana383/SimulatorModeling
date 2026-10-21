using UnityEngine;
using UnityEngine.InputSystem;

// Камера от третьего лица: летает по сфере вокруг пушки.
// Зажатая правая кнопка мыши + движение — вращение, колесо — приближение/отдаление
public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;            // за кем следим (пушка)
    [SerializeField] private float _pivotHeight = 3f;      // точка, вокруг которой вращаемся, — выше пушки
    // true — камера поворачивается вместе с пушкой (Q/E), то есть всегда остаётся «за спиной»
    [SerializeField] private bool _followTargetYaw = true;

    [Header("Вращение мышью")]
    [SerializeField] private float _mouseSensitivity = 0.2f; // градусов на пиксель движения мыши
    [SerializeField] private float _yaw = 15f;               // поворот вокруг пушки (влево-вправо), градусы
    [SerializeField] private float _pitch = 8f;              // наклон (вверх-вниз), градусы
    [SerializeField] private float _minPitch = 0f;           // ниже 0 камера уйдёт под землю
    [SerializeField] private float _maxPitch = 80f;

    [Header("Зум колесом")]
    [SerializeField] private float _distance = 10f;
    [SerializeField] private float _minDistance = 2f;
    [SerializeField] private float _maxDistance = 60f;
    [SerializeField] private float _zoomStep = 0.1f; // 10% расстояния за один щелчок колеса

    [Header("Не вылетать за туман")]
    // Плоскости тумана (бока, верх, низ). Их «up» смотрит внутрь поля. Туман виден только с одной стороны,
    // и снаружи камера увидела бы спрятанные за ним шары — поэтому камера к плоскости ближе _wallPadding не подходит
    [SerializeField] private Transform[] _fogPlanes;
    [SerializeField] private float _wallPadding = 1f;

    private void LateUpdate()
    {
        if (_target == null) return;

        HandleMouse();

        // Позиция на сфере: поворачиваем вектор «назад» на yaw/pitch и отходим на _distance от центра.
        // LateUpdate — после того, как пушка сдвинулась в Update, иначе камера дрожала бы на кадр позади
        float baseYaw = _followTargetYaw ? _target.eulerAngles.y : 0f;
        Quaternion rotation = Quaternion.Euler(_pitch, baseYaw + _yaw, 0f);
        Vector3 pivot = _target.position + Vector3.up * _pivotHeight;

        Vector3 back = -(rotation * Vector3.forward); // от центра к камере
        float distance = LimitByFog(pivot, back, _distance);

        transform.position = pivot + back * distance;
        transform.rotation = rotation;
    }

    // Если камера на расстоянии distance оказалась бы за плоскостью тумана — подвигаем её ближе к пушке.
    // _distance (то, что выбрал игрок колесом) не меняем: когда повернёшь камеру обратно, она снова отъедет
    private float LimitByFog(Vector3 pivot, Vector3 back, float distance)
    {
        if (_fogPlanes == null) return distance;

        foreach (Transform plane in _fogPlanes)
        {
            if (plane == null) continue;

            Vector3 normal = plane.up; // смотрит внутрь поля
            // Расстояние от центра вращения до плоскости (со знаком: + внутри поля)
            float pivotDepth = Vector3.Dot(pivot - plane.position, normal);
            // На сколько приближаемся к плоскости за каждый метр отъезда камеры
            float approach = -Vector3.Dot(back, normal);

            // Пушка сама за туманом или камера едет от плоскости — ограничивать нечего
            if (pivotDepth <= _wallPadding || approach <= 0f) continue;

            // pivotDepth - approach * d = _wallPadding  =>  d = (pivotDepth - _wallPadding) / approach
            distance = Mathf.Min(distance, (pivotDepth - _wallPadding) / approach);
        }

        return distance;
    }

    private void HandleMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        // Вращаем только с зажатой ПКМ — так курсор свободен, и камера не крутится от случайных движений
        if (mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue(); // сдвиг мыши в пикселях за кадр
            _yaw += delta.x * _mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - delta.y * _mouseSensitivity, _minPitch, _maxPitch);
        }

        // Величина прокрутки зависит от ОС и мыши (бывает 1, бывает 120 за щелчок), поэтому берём только знак.
        // Умножение (а не прибавление) делает зум одинаково плавным и вблизи, и вдали
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0f)
        {
            _distance *= 1f - Mathf.Sign(scroll) * _zoomStep;
            _distance = Mathf.Clamp(_distance, _minDistance, _maxDistance);
        }
    }
}
