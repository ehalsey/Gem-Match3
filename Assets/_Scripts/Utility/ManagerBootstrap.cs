using Rimaethon.Scripts.Managers;
using Scripts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Rimaethon.Scripts.Utility
{
    /// <summary>
    /// Bootstrap script that ensures all essential managers are created at game start.
    /// Add this to a GameObject in the InitializationScene.
    /// </summary>
    public class ManagerBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeManagers()
        {
            Debug.Log("[ManagerBootstrap] Initializing core managers...");

            // Create EventManager if it doesn't exist
            if (EventManager.Instance == null)
            {
                GameObject eventManagerObj = new GameObject("EventManager");
                eventManagerObj.AddComponent<EventManager>();
                DontDestroyOnLoad(eventManagerObj);
                Debug.Log("[ManagerBootstrap] EventManager created");
            }

            // Create SceneController if it doesn't exist
            if (SceneController.Instance == null)
            {
                GameObject sceneControllerObj = new GameObject("SceneController");
                sceneControllerObj.AddComponent<SceneController>();
                DontDestroyOnLoad(sceneControllerObj);
                Debug.Log("[ManagerBootstrap] SceneController created");
            }

            // Create EventSystem with InputSystemUIInputModule for the new Input System
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<EventSystem>();
                var inputModule = eventSystemObj.AddComponent<InputSystemUIInputModule>();

                // CRITICAL: InputSystemUIInputModule needs to be told to use default input actions
                // By default, when actionsAsset is null, it won't track input at all
                // We need to call AssignDefaultActions() or manually set it up
                Debug.Log("[ManagerBootstrap] Configuring InputSystemUIInputModule to use default actions...");

                // Force it to use the internal default actions
                // This is done by accessing the actionsAsset property which will auto-create defaults
                inputModule.AssignDefaultActions();

                Debug.Log("[ManagerBootstrap] InputSystemUIInputModule configured with default actions");

                DontDestroyOnLoad(eventSystemObj);
                Debug.Log("[ManagerBootstrap] EventSystem created with InputSystemUIInputModule");
            }

            Debug.Log("[ManagerBootstrap] Manager initialization complete!");
        }
    }
}
