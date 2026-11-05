using UnityEngine;
using UnityEngine.UI;

// Баннер финиша внизу по центру экрана: «ФИНИШ! Чистый пролёт!» (или «с касаниями»), время и касания.
// Висит showTime секунд и плавно гаснет за fadeTime. Итог при этом остаётся в панели слева сверху (GateHud).
// В режиме редактирования баннер виден с примером текста — чтобы его можно было двигать и править в сцене;
// во время игры он скрыт до финиша
public class FinishBanner : MonoBehaviour
{
    [SerializeField] private GateCourse course;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text titleText;
    [SerializeField] private Text detailsText;
    [SerializeField, Min(0f)] private float showTime = 4f;      // с, сколько баннер виден полностью
    [SerializeField, Min(0.01f)] private float fadeTime = 1f;   // с, за сколько гаснет

    private bool shown;
    private float timer;

    private void Start()
    {
        // CanvasGroup гасит баннер целиком (фон и оба текста) одним числом alpha
        group.alpha = 0f;
        group.blocksRaycasts = false; // баннер не должен перекрывать клики по панели «Воздух»
    }

    private void Update()
    {
        if (course == null || group == null) return;

        // Показываем один раз — в тот кадр, когда трасса стала пройденной
        if (!shown && course.Finished)
        {
            shown = true;
            timer = 0f;
            titleText.text = course.Clean
                ? "<color=#4c4>ФИНИШ! Чистый пролёт!</color>"
                : "<color=#e44>ФИНИШ — с касаниями</color>";
            detailsText.text = $"Время: {course.Elapsed:F2} с   ·   Касаний: {course.Touches}";
        }

        if (!shown) return;

        timer += Time.deltaTime;
        // Первые showTime секунд alpha = 1, потом линейно до 0 за fadeTime
        group.alpha = 1f - Mathf.Clamp01((timer - showTime) / fadeTime);
    }
}
