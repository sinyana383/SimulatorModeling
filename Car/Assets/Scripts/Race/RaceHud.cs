using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SimulationCourse
{
    /// <summary>
    /// Интерфейс заезда (OnGUI): внизу по центру — очки, рамки, маршрут, время, касания, прочность;
    /// по центру экрана — последнее событие, баннеры «ФИНИШ» и «КАРТИНГ РАЗБИТ». R перезапускает сцену.
    /// Телеметрия картинга (6 параметров задания) остаётся в левом верхнем углу — её рисует KartTelemetry.
    /// </summary>
    public sealed class RaceHud : MonoBehaviour
    {
        [SerializeField] private RaceCourse _course;
        [SerializeField] private RaceScore _score;
        [SerializeField] private KartCrash _crash;

        private GUIStyle _big, _mid;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private static string RouteName(RaceRoute r) => r switch
        {
            RaceRoute.Easy => "<color=#6d6>простой</color> (+1 за рамку)",
            RaceRoute.Hard => "<color=#f66>сложный</color> (+3 за рамку)",
            _ => "не выбран"
        };

        private void OnGUI()
        {
            if (_course == null || _score == null) return;
            EnsureStyles();

            string total = _course.RouteChosen ? _course.TotalOnRoute.ToString() : "?";
            float hp = _crash != null ? _crash.Health01 * 100f : 100f;
            string hpColor = hp > 60f ? "#6d6" : hp > 25f ? "#fc4" : "#f55";

            // Панель заезда — внизу по центру, чтобы не закрывать телеметрию задания (левый верхний угол)
            float width = Mathf.Min(470f, Screen.width - 20f);
            HudDrawer.DrawBottom(
                $"<size=22><b>Очки: {_score.Score}</b></size>   Рамки: {_course.Passed}/{total}   Маршрут: {RouteName(_course.Route)}\n" +
                $"Время: {_course.Elapsed:0.0} с   Касаний: {_course.Touches}   Прочность: <color={hpColor}>{hp:0}%</color>\n" +
                "<size=13>R — заново   Tab — настройки   P — пиксели</size>",
                (Screen.width - width) * 0.5f, width);

            float cy = Screen.height * 0.3f;
            if (_course.Finished)
            {
                Banner("<color=#6d6>ФИНИШ!</color>",
                    $"Очки: {_score.Score}   ·   Время: {_course.Elapsed:0.00} с   ·   Касаний: {_course.Touches}   ·   R — ещё раз", cy);
            }
            else if (_crash != null && _crash.Destroyed)
            {
                Banner("<color=#f55>КАРТИНГ РАЗБИТ</color>", "Нажмите R, чтобы начать заново", cy);
            }
            else if (Time.time - _score.LastMessageTime < 2f)
            {
                string color = _score.LastWasPenalty ? "#f66" : "#fd4";
                GUI.Label(new Rect(0f, cy, Screen.width, 50f), $"<color={color}>{_score.LastMessage}</color>", _mid);
            }
        }

        private void Banner(string title, string details, float y)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, y - 10f, Screen.width, 120f), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(0f, y, Screen.width, 60f), $"<b>{title}</b>", _big);
            GUI.Label(new Rect(0f, y + 62f, Screen.width, 40f), details, _mid);
        }

        private void EnsureStyles()
        {
            if (_big != null) return;
            _big = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 44, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _mid = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 24, alignment = TextAnchor.MiddleCenter };
            _mid.normal.textColor = Color.white;
        }
    }
}
