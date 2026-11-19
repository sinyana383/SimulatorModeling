using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Рисует многострочный текст с полупрозрачным фоном в левом верхнем углу (OnGUI).</summary>
    public static class HudDrawer
    {
        private static GUIStyle _style;

        public static void Draw(string text, float x = 10f, float y = 10f, float width = 560f)
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    richText = true,
                    fontSize = 16,
                    wordWrap = false,
                    padding = new RectOffset(10, 10, 8, 8)
                };
                _style.normal.textColor = Color.white;
            }

            var content = new GUIContent(text);
            float height = _style.CalcHeight(content, width);
            var rect = new Rect(x, y, width, height);

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;

            GUI.Label(rect, content, _style);
        }
    }
}
