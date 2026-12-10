using UnityEngine;

[DisallowMultipleComponent]
public sealed class MonsterVisualGlitch : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float minimumInterval = 2.5f;
    [SerializeField, Min(0.1f)] private float maximumInterval = 6f;
    [SerializeField, Min(0.01f)] private float pulseDuration = 0.07f;
    [SerializeField, Range(0f, 1f)] private float affectedRendererFraction = 0.35f;
    [SerializeField, Min(0f)] private float emissionIntensity = 1.5f;
    [SerializeField, Min(0f)] private float localJitter = 0.002f;
    [SerializeField] private Color[] glitchColors =
    {
        new Color(0.8f, 0.015f, 0.12f, 1f),
        new Color(0.02f, 0.4f, 0.8f, 1f)
    };

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Renderer[] renderers;
    private MaterialPropertyBlock[] originalBlocks;
    private MaterialPropertyBlock[] pulseBlocks;
    private bool[] changedRenderers;
    private Transform visualRoot;
    private float nextPulseIn;
    private float pulseTimer;
    private float gapTimer;
    private int pulsesRemaining;
    private bool jitterApplied;
    private Vector3 appliedJitter;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        originalBlocks = new MaterialPropertyBlock[renderers.Length];
        pulseBlocks = new MaterialPropertyBlock[renderers.Length];
        changedRenderers = new bool[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            originalBlocks[i] = new MaterialPropertyBlock();
            pulseBlocks[i] = new MaterialPropertyBlock();
            renderers[i].GetPropertyBlock(originalBlocks[i]);
        }

        Transform modelRoot = transform.Find("MonsterPSX");
        SkinnedMeshRenderer skinnedRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
        visualRoot = modelRoot != null ? modelRoot : skinnedRenderer != null ? skinnedRenderer.transform : null;
        ScheduleNextPulse();
    }

    private void Update()
    {
        RestoreJitter();

        if (pulseTimer > 0f)
        {
            pulseTimer -= Time.deltaTime;
            if (pulseTimer <= 0f)
            {
                RestoreMaterials();
                if (pulsesRemaining > 0)
                    gapTimer = Random.Range(0.025f, 0.09f);
                else
                    ScheduleNextPulse();
            }
            return;
        }

        if (gapTimer > 0f)
        {
            gapTimer -= Time.deltaTime;
            if (gapTimer <= 0f)
                BeginPulse();
            return;
        }

        nextPulseIn -= Time.deltaTime;
        if (nextPulseIn <= 0f)
        {
            pulsesRemaining = Random.Range(2, 5);
            BeginPulse();
        }
    }

    private void LateUpdate()
    {
        if (pulseTimer <= 0f || visualRoot == null || localJitter <= 0f)
            return;

        appliedJitter = new Vector3(
            Random.Range(-localJitter, localJitter),
            0f,
            Random.Range(-localJitter, localJitter));
        visualRoot.localPosition += appliedJitter;
        jitterApplied = true;
    }

    private void OnDisable()
    {
        RestoreJitter();
        RestoreMaterials();
    }

    private void BeginPulse()
    {
        if (glitchColors == null || glitchColors.Length == 0)
        {
            pulsesRemaining = 0;
            ScheduleNextPulse();
            return;
        }

        Color pulseColor = glitchColors[Random.Range(0, glitchColors.Length)];
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer target = renderers[i];
            if (target == null || !target.enabled || !target.gameObject.activeInHierarchy)
                continue;

            Material[] materials = target.sharedMaterials;
            bool supportsColor = false;
            bool supportsEmission = false;
            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];
                if (material == null)
                    continue;
                supportsColor |= material.HasProperty(BaseColorId) || material.HasProperty(ColorId);
                supportsEmission |= material.HasProperty(EmissionColorId);
            }

            bool isMainMesh = target is SkinnedMeshRenderer;
            if (!supportsColor || (!isMainMesh && Random.value > affectedRendererFraction))
                continue;

            target.GetPropertyBlock(pulseBlocks[i]);
            if (materials.Length > 0 && materials[0] != null)
            {
                if (materials[0].HasProperty(BaseColorId))
                    pulseBlocks[i].SetColor(BaseColorId, pulseColor);
                if (materials[0].HasProperty(ColorId))
                    pulseBlocks[i].SetColor(ColorId, pulseColor);
                if (supportsEmission)
                    pulseBlocks[i].SetColor(EmissionColorId, pulseColor * emissionIntensity);
            }
            target.SetPropertyBlock(pulseBlocks[i]);
            changedRenderers[i] = true;
        }

        pulsesRemaining--;
        pulseTimer = pulseDuration * Random.Range(0.75f, 1.25f);
    }

    private void RestoreMaterials()
    {
        if (renderers == null || originalBlocks == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (!changedRenderers[i])
                continue;
            if (renderers[i] != null)
                renderers[i].SetPropertyBlock(originalBlocks[i]);
            changedRenderers[i] = false;
        }
        pulseTimer = 0f;
    }

    private void RestoreJitter()
    {
        if (!jitterApplied)
            return;
        if (visualRoot != null)
            visualRoot.localPosition -= appliedJitter;
        jitterApplied = false;
    }

    private void ScheduleNextPulse()
    {
        float minimum = Mathf.Min(minimumInterval, maximumInterval);
        float maximum = Mathf.Max(minimumInterval, maximumInterval);
        nextPulseIn = Random.Range(minimum, maximum);
    }
}
