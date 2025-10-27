using UnityEngine;

namespace Rimaethon.Scripts.Utility
{
    /// <summary>
    /// Automatically fixes ScreenSpaceCamera canvases that are missing camera references.
    /// This is essential for UI raycasting to work properly.
    /// </summary>
    public class FixCanvasCameras : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            GameObject fixer = new GameObject("CanvasCameraFixer");
            fixer.AddComponent<FixCanvasCameras>();
            DontDestroyOnLoad(fixer);
            Debug.Log("[FixCanvasCameras] Initialized");
        }

        private void Start()
        {
            FixAllCanvases();
        }

        private void OnLevelWasLoaded(int level)
        {
            // Fix canvases whenever a new scene loads
            FixAllCanvases();
        }

        private void FixAllCanvases()
        {
            Debug.Log("[FixCanvasCameras] Checking all canvases...");

            Canvas[] allCanvases = FindObjectsOfType<Canvas>();
            int fixedCount = 0;

            foreach (Canvas canvas in allCanvases)
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
                {
                    if (canvas.worldCamera == null)
                    {
                        // Find the main camera
                        Camera mainCam = Camera.main;
                        if (mainCam != null)
                        {
                            canvas.worldCamera = mainCam;
                            Debug.Log("[FixCanvasCameras] Fixed canvas: " + canvas.gameObject.name + " - assigned Main Camera");
                            fixedCount++;
                        }
                        else
                        {
                            Debug.LogError("[FixCanvasCameras] Cannot fix canvas " + canvas.gameObject.name + " - No Main Camera found!");
                        }
                    }
                    else
                    {
                        Debug.Log("[FixCanvasCameras] Canvas OK: " + canvas.gameObject.name + " already has camera: " + canvas.worldCamera.name);
                    }
                }
            }

            Debug.Log("[FixCanvasCameras] Fixed " + fixedCount + " canvas(es)");
        }
    }
}
