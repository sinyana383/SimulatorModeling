using UnityEngine;

// Воздух, как в пушке и дроне. Ветер не толкает самолёт отдельной силой: каждая поверхность берёт
// скорость своей точки относительно воздуха v_отн = v − w(точка), и силы меняются сами.
//   • сопротивление вкл/выкл (по умолчанию вкл) — его читают поверхности и фюзеляж;
//   • общий ветер — вектор в осях мира, м/с (по умолчанию выкл);
//   • зоны турбулентности трассы — их ветер складывается с общим.
// Переключается галочками на панели «Воздух» (WindPanelGroupOne)
public class PlaneWindGroupOne : MonoBehaviour
{
    public bool DragEnabled = true;
    public bool Enabled;                                    // общий ветер
    public Vector3 WindVelocity = new Vector3(5f, 0f, 0f);  // м/с
    public bool TurbulenceEnabled = true;

    public Vector3 WindAt(Vector3 point)
    {
        Vector3 wind = Enabled ? WindVelocity : Vector3.zero;
        if (TurbulenceEnabled)
            foreach (PlaneTurbulenceZoneGroupOne zone in PlaneTurbulenceZoneGroupOne.All)
                wind += zone.WindAt(point);
        return wind;
    }
}
