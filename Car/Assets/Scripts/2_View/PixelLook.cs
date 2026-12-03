using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Пиксельный режим (включён с самого старта, клавиша P — выключить/включить): камера рисует в маленькую текстуру
    /// фиксированной высоты (360 строк), текстура растягивается на весь экран без сглаживания (FilterMode.Point).
    /// Высота фиксирована, поэтому на любом мониторе и при любом масштабе Windows картинка одинаковая.
    /// Интерфейс OnGUI остаётся чётким.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PixelLook : MonoBehaviour
    {
        [Tooltip("Сколько строк по вертикали в пиксельном режиме. Ширина — по пропорциям экрана.")]
        [SerializeField, Range(120, 720)] private int _targetHeight = 360;
        [SerializeField] private bool _on = true;

        private Camera _camera;
        private Camera _screenCamera;   // пустая камера, чтобы на экране всегда был хоть один кадр
        private RenderTexture _target;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            var go = new GameObject("PixelLook Screen") { hideFlags = HideFlags.HideAndDontSave };
            _screenCamera = go.AddComponent<Camera>();
            _screenCamera.cullingMask = 0;
            _screenCamera.clearFlags = CameraClearFlags.SolidColor;
            _screenCamera.backgroundColor = Color.black;
            _screenCamera.depth = _camera.depth - 1;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.pKey.wasPressedThisFrame) _on = !_on;

            if (!_on)
            {
                Release();
                return;
            }

            int h = Mathf.Min(_targetHeight, Screen.height);
            int w = Mathf.Max(64, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (_target == null || _target.width != w || _target.height != h)
            {
                Release();
                _target = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, name = "PixelLook" };
                _target.Create();
            }
            _camera.targetTexture = _target;
        }

        private void OnGUI()
        {
            if (!_on || _target == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = 10;   // рисуем позади остального интерфейса (у него depth = 0)
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _target, ScaleMode.StretchToFill, false);
        }

        private void OnDisable() => Release();

        private void OnDestroy()
        {
            Release();
            if (_screenCamera != null) Destroy(_screenCamera.gameObject);
        }

        private void Release()
        {
            if (_camera != null) _camera.targetTexture = null;
            if (_target != null)
            {
                _target.Release();
                Destroy(_target);
                _target = null;
            }
        }
    }
}
