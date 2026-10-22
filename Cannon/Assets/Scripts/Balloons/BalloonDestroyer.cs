using UnityEngine;

public class BalloonDestroyer : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        BalloonMovement balloon =
            other.GetComponentInParent<BalloonMovement>();

        if (balloon != null)
        {
            balloon.Pop();
        }
    }
}