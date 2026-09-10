using System.Collections.Generic;
using UnityEngine;

public class ForceVisualizer : MonoBehaviour
{
    [SerializeField] private bool _showForces = true;
    [SerializeField] private float _arrowScale = 0.1f; // 10 ньютонов дают стрелку в 1 метр
    
    public List<Force> Forces = new List<Force>(); // TODO: Не показывается в инспекторе
    
    public void OnDrawGizmos()  //вызывает каждый кадр для отладки, в редакторе рисует, но в игре нет
    {
        if (!_showForces || Forces == null) return;
        
        const float cubeScale = 0.1f;
        const float labelOffset = 0.1f;
        
        foreach (var force in Forces)
        {
            Gizmos.color = force.Color;
            Vector3 start = transform.position;
            Vector3 end = start + force.Vector * _arrowScale;
            Gizmos.DrawLine(start, end);
            Gizmos.DrawWireCube(end, Vector3.one*cubeScale);
#if UNITY_EDITOR // Директива. Работает в editor, но не в билде
            UnityEditor.Handles.Label(end + Vector3.up*labelOffset, force.Name);
#endif
        }
    }

    public void AddForce(Vector3 force, Color color, string name)
    {
        Forces.Add(new Force(force, color, name));
    }
}
