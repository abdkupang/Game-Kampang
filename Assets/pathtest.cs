using Pathfinding;
using UnityEngine;

public class AstarRuntimeFix : MonoBehaviour
{
    private void Awake()
    {
        if (AstarPath.active != null)
        {
            AstarPath.active.logPathResults = PathLog.None;
        }
    }
}
