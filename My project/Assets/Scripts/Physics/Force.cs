using UnityEngine;

[System.Serializable]
public class Force
{
    public Vector3 Vector;
    public Color Color;
    public string Name;

    public Force(Vector3 vector, Color color, string name)
    {
        Vector = vector;
        Color = color;
        Name = name;
    }
}
