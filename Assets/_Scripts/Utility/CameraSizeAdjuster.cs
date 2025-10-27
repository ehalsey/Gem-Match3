using UnityEngine;

public class CameraSizeAdjuster : MonoBehaviour
{
	private Camera _camera;
	// Start is called before the first frame update
	void Start()
	{
		_camera = GetComponent<Camera>();
		// Set to 6 to zoom in on 2x scaled gems
		_camera.orthographicSize = 6f;
	}

}
