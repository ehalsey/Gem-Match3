using UnityEngine;
using UnityEngine.EventSystems;

namespace Rimaethon.Scripts.Utility
{
    /// <summary>
    /// Ensures an EventSystem exists in the scene for UI input to work.
    /// Attach this to any GameObject in scenes that have UI.
    /// </summary>
    public class EnsureEventSystem : MonoBehaviour
    {
        private void Awake()
        {
            // Check if there's already an EventSystem in the scene
            if (FindObjectOfType<EventSystem>() == null)
            {
                // Create a new GameObject with EventSystem
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<EventSystem>();
                eventSystemObj.AddComponent<StandaloneInputModule>();

                Debug.Log("EventSystem was missing and has been automatically created.");
            }
        }
    }
}
