using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Метка «полотно трассы» (дороги и площадки). KartCrash не считает ударом боковые контакты с ним:
    /// на стыке дороги и площадки PhysX иногда даёт «фантомный» контакт ребром с горизонтальной нормалью.
    /// Приземление на полотно (нормаль вверх) по-прежнему считается.
    /// </summary>
    public sealed class RaceSurface : MonoBehaviour
    {
    }
}
