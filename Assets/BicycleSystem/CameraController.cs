using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
	public Transform target;
	[Space(10)]
	public float sensitivity;

	Transform camPos;
	Vector3 camOffset;

	[SerializeField] float keepAtDist_Col = 0.75f;
	[SerializeField]LayerMask collidesWith;	
	
	private void Start()
	{		
		camPos = transform.GetChild(0);
		camOffset += camPos.localPosition;
		camPos.localPosition = camOffset;
	}
	// Update is called once per frame
	void Update()
	{
		if (target == null || camPos == null) return;
		transform.position = target.position;
		ThirdPersonRotate();
		CheckCamCollisionOffset();
		ZoomCamera();
	}

	void ZoomCamera()
	{
		var mouse = Mouse.current;
		if (mouse == null) return;
		float scrollY = mouse.scroll.ReadValue().y * 0.01f;
		camOffset.z = Mathf.Clamp(camOffset.z + scrollY * 10f * Time.deltaTime, -12f, -2f);
	}

	private void ThirdPersonRotate()
	{
		float mouseX = 0f;
		float mouseY = 0f;
		bool manualOrbit = false;

		var mouse = Mouse.current;
		if (mouse != null && (mouse.rightButton.isPressed || mouse.leftButton.isPressed))
		{
			Vector2 delta = mouse.delta.ReadValue() * 0.15f;
			mouseX = delta.x;
			mouseY = delta.y;
			manualOrbit = true;
		}

		if (manualOrbit)
		{
			transform.Rotate(Vector3.up * mouseX * sensitivity, Space.World);
			float currentXRotation = transform.eulerAngles.x;
			if (currentXRotation > 180f) currentXRotation -= 360f;
			float clampedXRotation = Mathf.Clamp(currentXRotation - mouseY * sensitivity, -15f, 70f);
			transform.rotation = Quaternion.Euler(clampedXRotation, transform.eulerAngles.y, 0f);
		}
		else
		{
			// Smoothly follow behind the bicycle when not manually orbiting
			float desiredYaw = target.eulerAngles.y;
			float smoothYaw = Mathf.LerpAngle(transform.eulerAngles.y, desiredYaw, Time.deltaTime * 4f);
			float currentX = transform.eulerAngles.x;
			if (currentX > 180f) currentX -= 360f;
			float smoothX = Mathf.Lerp(currentX, 18f, Time.deltaTime * 3f);
			transform.rotation = Quaternion.Euler(smoothX, smoothYaw, 0f);
		}
	}
	private void CheckCamCollisionOffset()
	{
		//Vector3 worldPos = transform.position;
		RaycastHit hit;
		// Does the ray intersect any objects excluding the Unselected layers
		if (Physics.Raycast(transform.position, camPos.TransformDirection(Vector3.back), out hit, Mathf.Abs(camOffset.z) + keepAtDist_Col, collidesWith))
		{
			Vector3 colCorrectedPos = hit.point;
			camPos.position = colCorrectedPos - camPos.TransformDirection(Vector3.back) * (keepAtDist_Col); //minus 0.5 in the direction of the camera, this is why we add 0.5 in the cast before.
			Debug.DrawRay(transform.position, camPos.TransformDirection(Vector3.back) * hit.distance, Color.red);			
		}
		else
		{
			camPos.localPosition = camOffset;
			Debug.DrawRay(transform.position, camPos.TransformDirection(Vector3.back) * 100, Color.blue);
		}
	}

}
