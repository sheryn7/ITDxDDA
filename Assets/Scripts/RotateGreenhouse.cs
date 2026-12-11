using UnityEngine;

public class RotateGreenhouse : MonoBehaviour
{
    public Transform greenhouseModel;
    public float rotationAngle = 45f;

    public void Rotate()
    {
        if (greenhouseModel != null)
        {
            greenhouseModel.Rotate(
                Vector3.forward,
                rotationAngle,
                Space.Self
            );
        }
    }
}