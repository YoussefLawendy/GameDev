using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// Renders NavMesh path from player to current delivery target on the mini-map.
/// Attach to the player or a dedicated MiniMap manager object.
/// Ensures the LineRenderer (and any children) are moved to the named mini-map layer at runtime.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class MiniMapPathRenderer : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The player/car transform to calculate path from")]
    [SerializeField] private Transform player;

    [Header("Path Settings")]
    [Tooltip("How often to recalculate the path (seconds)")]
    [SerializeField] private float updateInterval = 0.25f;

    [Tooltip("Height offset for the path line (so it renders above the ground on mini-map)")]
    [SerializeField] private float pathHeightOffset = 0.5f;

    [Tooltip("Max distance to sample NavMesh position")]
    [SerializeField] private float navMeshSampleDistance = 10f;

    [Header("Line Renderer Settings")]
    [Tooltip("Width of the path line")]
    [SerializeField] private float lineWidth = 2f;

    [Tooltip("Color of the path line for pickup targets")]
    [SerializeField] private Color pickupPathColor = Color.yellow;

    [Tooltip("Color of the path line for delivery/parking targets")]
    [SerializeField] private Color deliveryPathColor = Color.green;

    [Header("Mini-Map Layer")]
    [Tooltip("Layer name for the path line. Create this layer and configure cameras below.")]
    [SerializeField] private string miniMapLayer = "MiniMap";

    [Header("Camera Setup (for layer visibility)")]
    [Tooltip("Your main game camera - will EXCLUDE the mini-map layer")]
    [SerializeField] private Camera mainCamera;
    
    [Tooltip("Your mini-map camera (renders to RenderTexture) - will INCLUDE the mini-map layer")]
    [SerializeField] private Camera miniMapCamera;

    private LineRenderer lineRenderer;
    private NavMeshPath navPath;
    private float lastUpdateTime;

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        navPath = new NavMeshPath();
        SetupLineRenderer();
        SetupCameraLayers();
    }

    void SetupCameraLayers()
    {
        int layer = LayerMask.NameToLayer(miniMapLayer);
        if (layer == -1)
        {
            Debug.LogError($"MiniMapPathRenderer: Layer '{miniMapLayer}' not found! Create it in Edit → Project Settings → Tags and Layers");
            return;
        }

        int layerMask = 1 << layer;

        // Main camera should NOT see the mini-map layer
        if (mainCamera != null)
        {
            mainCamera.cullingMask &= ~layerMask; // Remove layer from culling mask
            Debug.Log($"Main camera now excludes layer '{miniMapLayer}'");
        }
        else
        {
            // Try to find main camera automatically
            Camera main = Camera.main;
            if (main != null)
            {
                main.cullingMask &= ~layerMask;
                Debug.Log($"Auto-configured Main Camera to exclude layer '{miniMapLayer}'");
            }
        }

        // Mini-map camera SHOULD see the mini-map layer
        if (miniMapCamera != null)
        {
            miniMapCamera.cullingMask |= layerMask; // Add layer to culling mask
            Debug.Log($"Mini-map camera now includes layer '{miniMapLayer}'");
        }
    }

    void SetupLineRenderer()
    {
        // Basic line renderer setup
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 0;
        lineRenderer.useWorldSpace = true;

        // Visual polish
        lineRenderer.alignment = LineAlignment.View; // keeps it readable on top-down camera
        lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        // Ensure material exists
        if (lineRenderer.material == null || lineRenderer.material.name.Contains("Default"))
        {
            lineRenderer.material = new Material(Shader.Find("Sprites/Default")); // good for simple solid color lines
        }

        // Ensure the layer exists and move this object + children to that layer
        int layer = LayerMask.NameToLayer(miniMapLayer);
        if (layer == -1)
        {
            Debug.LogError($"MiniMapPathRenderer: Layer '{miniMapLayer}' does not exist. Please add it in Edit → Project Settings → Tags and Layers.");
        }
        else
        {
            SetLayerRecursively(gameObject, layer);
        }
    }

    void Update()
    {
        if (player == null) return;
        if (DeliveryManager.Instance == null) return;

        // Throttle updates
        if (Time.time - lastUpdateTime < updateInterval) return;
        lastUpdateTime = Time.time;

        UpdatePath();
    }

    void UpdatePath()
    {
        var dm = DeliveryManager.Instance;

        // Get current target from DeliveryManager
        Transform currentTarget = dm.GetCurrentTarget();

        // Set color based on phase
        if (dm.phase == DeliveryManager.Phase.Pickup)
        {
            lineRenderer.startColor = pickupPathColor;
            lineRenderer.endColor = pickupPathColor;
        }
        else
        {
            lineRenderer.startColor = deliveryPathColor;
            lineRenderer.endColor = deliveryPathColor;
        }

        if (currentTarget == null)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        Vector3 startPos = player.position;
        Vector3 endPos = currentTarget.position;

        // Calculate path using NavMesh (no agent needed)
        NavMeshHit startHit, endHit;
        if (NavMesh.SamplePosition(startPos, out startHit, navMeshSampleDistance, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(endPos, out endHit, navMeshSampleDistance, NavMesh.AllAreas))
        {
            if (NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, navPath))
            {
                DrawPath(navPath.corners);
                return;
            }
        }

        // Fallback: draw straight line if no NavMesh path found
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, startPos + Vector3.up * pathHeightOffset);
        lineRenderer.SetPosition(1, endPos + Vector3.up * pathHeightOffset);
    }

    void DrawPath(Vector3[] corners)
    {
        if (corners == null || corners.Length == 0)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        lineRenderer.positionCount = corners.Length;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 pos = corners[i] + Vector3.up * pathHeightOffset;
            lineRenderer.SetPosition(i, pos);
        }
    }

    /// <summary>
    /// Force immediate path update (call after phase changes)
    /// </summary>
    public void ForceUpdatePath()
    {
        lastUpdateTime = 0f;
    }

    void OnDisable()
    {
        if (lineRenderer != null)
            lineRenderer.positionCount = 0;
    }

    // Recursively set layer for this object and children
    void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}
