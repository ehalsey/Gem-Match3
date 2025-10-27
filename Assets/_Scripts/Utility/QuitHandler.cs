using UnityEngine;

public class QuitHandler : MonoBehaviour
{
    void Update()
    {
        // Escape key or Alt+F4 to quit
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
