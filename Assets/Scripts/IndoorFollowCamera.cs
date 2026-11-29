using UnityEngine;

/// <summary>
/// CSC495 Lab 09 - Listing 2.
/// Smooth above/behind follow camera so the open-roof indoor level stays visible.
/// Attach to the Main Camera and drag the Player ROOT into Target.
/// </summary>
public class IndoorFollowCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 12f, -8f);
    public float smoothness = 8f;
    public float lookHeight = 1f;

    private void LateUpdate()
    {
        if (target == null) return;

        // Frame-rate independent smoothing toward the desired position.
        Vector3 desiredPosition = target.position + offset;
        float blend = 1f - Mathf.Exp(-smoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
        transform.LookAt(target.position + Vector3.up * lookHeight);
    }
}
