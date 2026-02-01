using UnityEngine;

public class AudioHardTest : MonoBehaviour
{
    public AudioClip testClip;

    private void Start()
    {
        Debug.Log("AUDIO HARD TEST START");

        if (FindObjectsOfType<AudioListener>().Length == 0)
        {
            Debug.LogError("TIDAK ADA AudioListener");
            return;
        }

        if (testClip == null)
        {
            Debug.LogError("TEST CLIP BELUM DIISI");
            return;
        }

        AudioSource.PlayClipAtPoint(testClip, Vector3.zero);
    }
}
