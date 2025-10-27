using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Rimaethon.Scripts.Utility
{
    /// <summary>
    /// Debugging script to diagnose why UI clicks aren't working.
    /// Automatically creates itself at runtime.
    /// </summary>
    public class ClickDebugger : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            GameObject debugger = new GameObject("ClickDebugger");
            debugger.AddComponent<ClickDebugger>();
            DontDestroyOnLoad(debugger);
            Debug.Log("[ClickDebugger] Initialized - will log all mouse clicks");
        }
        private void Update()
        {
            // Check for mouse button press
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Debug.Log("[ClickDebugger] Mouse LEFT BUTTON PRESSED at position: " + Mouse.current.position.ReadValue());

                // Check if EventSystem exists
                EventSystem eventSystem = EventSystem.current;
                if (eventSystem == null)
                {
                    Debug.LogError("[ClickDebugger] No EventSystem found!");
                    return;
                }

                Debug.Log("[ClickDebugger] EventSystem found: " + eventSystem.name);

                // Check what the EventSystem is currently selecting
                if (eventSystem.currentSelectedGameObject != null)
                {
                    Debug.Log("[ClickDebugger] EventSystem currently selected: " + eventSystem.currentSelectedGameObject.name);
                }
                else
                {
                    Debug.Log("[ClickDebugger] EventSystem has nothing selected");
                }

                // Check if we're over a UI element
                if (EventSystem.current.IsPointerOverGameObject())
                {
                    Debug.Log("[ClickDebugger] Pointer IS over a UI element!");

                    // Get raycast results
                    PointerEventData pointerData = new PointerEventData(EventSystem.current);
                    pointerData.position = Mouse.current.position.ReadValue();

                    var results = new System.Collections.Generic.List<RaycastResult>();
                    EventSystem.current.RaycastAll(pointerData, results);

                    Debug.Log("[ClickDebugger] UI Raycast hit " + results.Count + " objects:");
                    foreach (var result in results)
                    {
                        Debug.Log("[ClickDebugger]   - Hit: " + result.gameObject.name + " (depth: " + result.depth + ")");
                    }
                }
                else
                {
                    Debug.LogWarning("[ClickDebugger] Pointer is NOT over any UI element!");
                }

                // Check input module
                var inputModule = eventSystem.currentInputModule;
                if (inputModule != null)
                {
                    Debug.Log("[ClickDebugger] Input module: " + inputModule.GetType().Name + " (enabled: " + inputModule.enabled + ")");

                    // Check if input module is properly configured
                    var uiInputModule = inputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
                    if (uiInputModule != null)
                    {
                        Debug.Log("[ClickDebugger] InputSystemUIInputModule point action: " +
                                  (uiInputModule.point != null ? "CONFIGURED" : "NULL - THIS IS THE PROBLEM!"));
                    }
                }
                else
                {
                    Debug.LogError("[ClickDebugger] No input module found on EventSystem!");
                }

                // Check all GraphicRaycasters in the scene
                var raycasters = FindObjectsOfType<UnityEngine.UI.GraphicRaycaster>();
                Debug.Log("[ClickDebugger] Found " + raycasters.Length + " GraphicRaycaster(s) in scene:");
                foreach (var raycaster in raycasters)
                {
                    var canvas = raycaster.GetComponent<Canvas>();
                    string cameraInfo = "NO CANVAS";
                    if (canvas != null)
                    {
                        cameraInfo = canvas.renderMode.ToString();
                        if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
                        {
                            cameraInfo += " | Camera: " + (canvas.worldCamera != null ? canvas.worldCamera.name : "NULL!!!");
                            cameraInfo += " | PlaneDistance: " + canvas.planeDistance;
                        }
                        cameraInfo += " | SortOrder: " + canvas.sortingOrder;
                    }
                    Debug.Log("[ClickDebugger]   - Raycaster on: " + raycaster.gameObject.name +
                              " | Enabled: " + raycaster.enabled +
                              " | " + cameraInfo +
                              " | Active: " + raycaster.gameObject.activeInHierarchy);
                }

                // Check buttons in the scene
                var buttons = FindObjectsOfType<UnityEngine.UI.Button>();
                Debug.Log("[ClickDebugger] Found " + buttons.Length + " Button(s) in scene:");
                for (int i = 0; i < Mathf.Min(buttons.Length, 3); i++) // Show first 3 buttons
                {
                    var btn = buttons[i];
                    var image = btn.GetComponent<UnityEngine.UI.Image>();
                    var rectTransform = btn.GetComponent<RectTransform>();
                    string posInfo = rectTransform != null ? " | WorldPos: " + rectTransform.position.ToString("F2") : "";
                    Debug.Log("[ClickDebugger]   - Button: " + btn.gameObject.name +
                              " | Interactable: " + btn.interactable +
                              " | Image.raycastTarget: " + (image != null ? image.raycastTarget.ToString() : "NO IMAGE") +
                              " | Active: " + btn.gameObject.activeInHierarchy +
                              " | Layer: " + LayerMask.LayerToName(btn.gameObject.layer) +
                              posInfo);
                }

                // Check Camera settings
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    Debug.Log("[ClickDebugger] Main Camera: " + mainCam.name +
                              " | CullingMask: " + LayerMask.LayerToName(5) + " included? " + ((mainCam.cullingMask & (1 << 5)) != 0) +
                              " | Position: " + mainCam.transform.position +
                              " | Rotation: " + mainCam.transform.eulerAngles);
                }
                else
                {
                    Debug.LogError("[ClickDebugger] No Main Camera found!");
                }

                // Check Canvas world cameras match main camera
                foreach (var raycaster in raycasters)
                {
                    var canvas = raycaster.GetComponent<Canvas>();
                    if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
                    {
                        if (canvas.worldCamera != mainCam)
                        {
                            Debug.LogError("[ClickDebugger] PROBLEM: Canvas '" + canvas.gameObject.name + "' worldCamera does NOT match Main Camera!");
                        }
                    }
                }

                // Manual Physics raycast test
                if (mainCam != null)
                {
                    Ray ray = mainCam.ScreenPointToRay(Mouse.current.position.ReadValue());
                    RaycastHit hit;
                    if (Physics.Raycast(ray, out hit, 100f))
                    {
                        Debug.Log("[ClickDebugger] Physics raycast HIT: " + hit.collider.gameObject.name + " at distance: " + hit.distance);
                    }
                    else
                    {
                        Debug.Log("[ClickDebugger] Physics raycast hit NOTHING in front of camera");
                    }
                }
            }
        }
    }
}
