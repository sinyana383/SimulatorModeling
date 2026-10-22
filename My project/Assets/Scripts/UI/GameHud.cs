using TMPro;
using UnityEngine;

// Интерфейс поверх игры (Canvas в сцене): счёт слева сверху, управление справа сверху,
// параметры следующего ядра слева снизу. Сами панели и тексты собраны в сцене — их видно и в режиме
// редактирования. Скрипт только обновляет числа во время игры. Текст управления не меняется — он написан прямо в сцене
public class GameHud : MonoBehaviour
{
    [SerializeField] private CannonController _cannon;
    [SerializeField] private TargetSpawner _spawner;

    [Header("Тексты")]
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _statsText;

    private void Update()
    {
        if (_scoreText != null && _cannon != null && _spawner != null)
            _scoreText.text = BuildScore();

        if (_statsText != null && _cannon != null)
            _statsText.text = BuildStats();
    }

    private string BuildScore()
    {
        int shots = _cannon.ShotsCount;
        int hits = _spawner.HitsCount;
        // Точность в процентах; до первого выстрела делить на 0 нельзя
        int accuracy = shots > 0 ? Mathf.RoundToInt(100f * hits / shots) : 0;

        // <b>, <size> — теги форматирования TextMeshPro (как в HTML)
        return $"<size=140%><b>СЧЁТ: {hits}</b></size>\n" +
               $"Точность: {accuracy}%";
    }

    private string BuildStats()
    {
        return "<b>Следующее ядро</b>\n" +
               $"Масса: {_cannon.NextMass:F2} кг\n" +
               $"Радиус: {_cannon.NextRadius:F3} м\n" +
               $"Угол ствола: {_cannon.CurPitch:F0}°";
    }
}
