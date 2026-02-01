using UnityEngine;

public class Physics2DDebugger : MonoBehaviour
{
    void Awake()
    {
        Debug.Log("Physics2D.simulationMode = " + Physics2D.simulationMode);
    }
}
