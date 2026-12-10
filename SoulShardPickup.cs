using UnityEngine;

[RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
public class SoulShardPickup : MonoBehaviour
{
    [SerializeField] private float interactionDistance = 100f;
    [SerializeField] private Light shardLight;

    private SphereCollider pickupCollider;
    private Renderer shardRenderer;
    private ChapterOneGameplayUI gameplayUI;
    private bool collected;

    private void Awake()
    {
        pickupCollider = GetComponent<SphereCollider>();
        pickupCollider.isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        shardRenderer = GetComponentInChildren<Renderer>(true);
        if (shardRenderer != null)
        {
            Bounds bounds = shardRenderer.bounds;
            pickupCollider.center = transform.InverseTransformPoint(bounds.center);
            pickupCollider.radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * 1.5f;
        }

        if (shardLight == null)
        {
            shardLight = GetComponentInChildren<Light>(true);
            if (shardLight == null)
            {
                GameObject lightObject = new GameObject("SoulShardGlow");
                lightObject.transform.SetParent(transform, false);
                shardLight = lightObject.AddComponent<Light>();
                shardLight.type = LightType.Point;
                shardLight.color = new Color(0.55f, 0.82f, 1f);
                shardLight.intensity = 1.5f;
                shardLight.range = 120f;
                shardLight.shadows = LightShadows.None;
            }
        }
    }

private void Start()
    {
        gameplayUI = FindAnyObjectByType<ChapterOneGameplayUI>();
        if (gameplayUI == null)
            Debug.LogError("SoulShardPickup requires ChapterOneGameplayUI in the scene.", this);
    }



public float GetInteractionDistance()
    {
        return interactionDistance;
    }

public Vector3 GetInteractionPosition()
    {
        return shardRenderer != null ? shardRenderer.bounds.center : transform.position;
    }


    public bool TryCollect()
    {
        if (collected || gameplayUI == null)
            return false;

        collected = true;
        gameplayUI.CollectSoulShard();
        Destroy(gameObject);
        return true;
    }


}
