using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;

public class ChapterOneGameplayUI : MonoBehaviour
{
    [Header("Mode")]
    [SerializeField] private bool readerMode = true;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float readerFieldOfView = 68f;
    [SerializeField] private float characterFieldOfView = 58f;

    [Header("Progress")]
    [SerializeField, Range(0f, 1f)] private float sanity = 1f;
    [Header("Sanity Rates")]
    [SerializeField, Min(0f)] private float characterModeSanityDrainPerSecond = 0.025f;
    [SerializeField, Min(0f)] private float readerModeSanityRecoveryPerSecond = 0.05f;
    [SerializeField] private int fableShardsCollected;
    [SerializeField] private int fableShardGoal = 3;
    [SerializeField] private bool truthShardCollected;

    private Slider sanitySlider;
    private Toggle modeToggle;
    private TMP_Text modeLabel;
    private TMP_Text sanityLabel;
    private TMP_Text shardLabel;
    
    private TMP_Text interactionLabel;
    private TMP_Text completionLabel;
private TMP_Text truthLabel;
    private Image modeIcon;
    private Sprite readerBarEmpty;
    private Sprite characterBarFull;
    private Sprite readerHealthEmpty;
    private Sprite characterHealthFull;
    
    private SoulShardPickup[] soulShardPickups;
    private Transform playerTransform;
    private CharacterController playerCharacterController;
private CanvasGroup hudGroup;
    private GameObject hudPanel;
    [Header("Death Sequence")]
    [SerializeField] private Texture2D bloodSplatterTexture;
    [SerializeField, Min(0f)] private float deathScreenDuration = 2.5f;
    private CanvasGroup deathOverlayGroup;
    private bool isDead;

private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        GameObject playerObject = GameObject.Find("CharacterPlayer");
        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
            playerCharacterController = playerObject.GetComponent<CharacterController>();
        }
        soulShardPickups = FindObjectsByType<SoulShardPickup>(FindObjectsSortMode.None);

        BuildHud();
        ApplyMode(false);
    }

private void Update()
    {
        if (isDead)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.cKey.wasPressedThisFrame)
                SetReaderMode(false);
            else if (keyboard.rKey.wasPressedThisFrame)
                SetReaderMode(true);
            else if (keyboard.tabKey.wasPressedThisFrame)
                SetReaderMode(!readerMode);
        }

        float sanityChangePerSecond = readerMode
            ? readerModeSanityRecoveryPerSecond
            : -characterModeSanityDrainPerSecond;
        SetSanity(sanity + sanityChangePerSecond * Time.deltaTime);

        if (truthShardCollected)
        {
            ClearInteractionPrompt();
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                UnityEngine.SceneManagement.SceneManager.LoadScene("Library Hub");
        }
        else
        {
            UpdateInteractionPrompt();
        }

        UpdateHud();
    }

    public void SetReaderMode(bool enabled)
    {
        readerMode = enabled;
        ApplyMode(true);
    }

    public bool IsReaderMode => readerMode;
    public bool IsDead => isDead;

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        ClearInteractionPrompt();
        if (hudPanel != null)
            hudPanel.SetActive(false);

        ThirdPersonPlayerController playerController = GetComponent<ThirdPersonPlayerController>();
        if (playerController != null)
            playerController.enabled = false;

        if (deathOverlayGroup != null)
        {
            deathOverlayGroup.gameObject.SetActive(true);
            deathOverlayGroup.alpha = 1f;
        }

        StartCoroutine(ReturnToLibraryAfterDeath());
    }

    private IEnumerator ReturnToLibraryAfterDeath()
    {
        yield return new WaitForSecondsRealtime(deathScreenDuration);
        UnityEngine.SceneManagement.SceneManager.LoadScene("Library Hub");
    }

    private void BuildDeathOverlay(Transform canvasTransform)
    {
        GameObject overlayObject = new GameObject("DeathOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        overlayObject.transform.SetParent(canvasTransform, false);
        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image bloodImage = overlayObject.GetComponent<Image>();
        bloodImage.raycastTarget = false;
        bloodImage.preserveAspect = false;
        if (bloodSplatterTexture != null)
            bloodImage.sprite = Sprite.Create(bloodSplatterTexture, new Rect(0f, 0f, bloodSplatterTexture.width, bloodSplatterTexture.height), new Vector2(0.5f, 0.5f));

        deathOverlayGroup = overlayObject.GetComponent<CanvasGroup>();
        deathOverlayGroup.alpha = 0f;
        deathOverlayGroup.interactable = false;
        deathOverlayGroup.blocksRaycasts = false;

        TMP_Text deathLabel = CreateCenteredLabel(overlayObject.transform, "DeathPrompt", "You have died!", 56, Color.white, new Vector2(900f, 140f), Vector2.zero);
        deathLabel.fontStyle = FontStyles.Bold;
        deathLabel.outlineWidth = 0.35f;
        deathLabel.outlineColor = new Color(0.18f, 0f, 0f, 1f);
        overlayObject.SetActive(false);
    }

    public void SetSanity(float normalizedValue)
    {
        sanity = Mathf.Clamp01(normalizedValue);
        UpdateHud();
        if (sanity <= 0f)
            Die();
    }

    public void DrainSanity(float amount)
    {
        SetSanity(sanity - Mathf.Abs(amount));
    }

    public void RestoreSanity(float amount)
    {
        SetSanity(sanity + Mathf.Abs(amount));
    }

public void CollectFableShard()
    {
        CollectSoulShard();
    }

    public void CollectSoulShard()
    {
        if (truthShardCollected)
            return;

        fableShardsCollected = Mathf.Clamp(fableShardsCollected + 1, 0, Mathf.Max(1, fableShardGoal));
        truthShardCollected = fableShardsCollected >= Mathf.Max(1, fableShardGoal);
        if (truthShardCollected && completionLabel != null)
        {
            completionLabel.text = "CHAPTER 1 COMPLETE\nAll Soul Shards found. Press E to return to the Library.";
            completionLabel.gameObject.SetActive(true);
        }
        UpdateHud();
    }

    public void SetInteractionPrompt(string message)
    {
        if (interactionLabel == null || truthShardCollected)
            return;

        interactionLabel.text = message;
        interactionLabel.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }

    public void ClearInteractionPrompt()
    {
        if (interactionLabel != null)
            interactionLabel.gameObject.SetActive(false);
    }

private void UpdateInteractionPrompt()
    {
        if (truthShardCollected || playerTransform == null)
        {
            ClearInteractionPrompt();
            return;
        }

        SoulShardPickup nearestPickup = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; soulShardPickups != null && i < soulShardPickups.Length; i++)
        {
            SoulShardPickup pickup = soulShardPickups[i];
            if (pickup == null || !pickup.isActiveAndEnabled)
                continue;

            Vector3 shardPosition = pickup.GetInteractionPosition();
            Vector3 playerPosition = playerCharacterController != null
                ? playerCharacterController.bounds.ClosestPoint(shardPosition)
                : playerTransform.position;
            float distance = Vector3.Distance(playerPosition, shardPosition);
            if (distance <= pickup.GetInteractionDistance() && distance < nearestDistance)
            {
                nearestPickup = pickup;
                nearestDistance = distance;
            }
        }

        if (nearestPickup == null)
        {
            ClearInteractionPrompt();
            return;
        }

        SetInteractionPrompt("Press E to pick up Soul Shard");
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && nearestPickup.TryCollect())
            ClearInteractionPrompt();
    }


    public void CollectTruthShard()
    {
        truthShardCollected = true;
        UpdateHud();
    }

    private void ApplyMode(bool playFeedback)
    {
        if (playerCamera != null)
            playerCamera.fieldOfView = readerMode ? readerFieldOfView : characterFieldOfView;

        if (modeToggle != null)
            modeToggle.SetIsOnWithoutNotify(readerMode);

        if (modeLabel != null)
            modeLabel.text = readerMode ? "READER MODE | HIDDEN FROM MONSTER" : "CHARACTER MODE | VISIBLE TO MONSTER";

        if (playFeedback)
            UpdateHud();
    }

    private void BuildHud()
    {
        GameObject canvasObject = GameObject.Find("ChapterOneHUD");
        if (canvasObject == null)
        {
            canvasObject = new GameObject("ChapterOneHUD");
            canvasObject.transform.SetParent(null, false);
            canvasObject.transform.position = Vector3.zero;
            canvasObject.transform.rotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one;
        }
        Transform existingPanel = canvasObject.transform.Find("HUDPanel");
        if (existingPanel != null)
        {
            if (Application.isPlaying)
                Destroy(existingPanel.gameObject);
            else
                DestroyImmediate(existingPanel.gameObject);
        }


        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
            canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        if (canvasObject.GetComponent<GraphicRaycaster>() == null)
            canvasObject.AddComponent<GraphicRaycaster>();
        hudGroup = canvasObject.GetComponent<CanvasGroup>();
        if (hudGroup == null)
            hudGroup = canvasObject.AddComponent<CanvasGroup>();

        hudPanel = CreatePanel("HUDPanel", canvasObject.transform, new Vector2(420f, 220f), new Vector2(40f, -40f), new Color(0.025f, 0.03f, 0.035f, 0.86f));
        GameObject panel = hudPanel;
        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(22, 22, 18, 18);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;

        modeLabel = CreateLabel("ModeLabel", panel.transform, "READER MODE  |  SAFE OBSERVATION", 20, new Color(0.75f, 0.9f, 0.88f));
        modeToggle = CreateToggle("ModeToggle", panel.transform, "C: Character (visible) | R: Reader (safe)");
        TMP_Text modeControlsLabel = modeToggle.transform.Find("Label").GetComponent<TMP_Text>();
        modeControlsLabel.fontSize = 12f;
        modeToggle.isOn = readerMode;
        modeToggle.onValueChanged.AddListener(SetReaderMode);

        sanityLabel = CreateLabel("SanityLabel", panel.transform, "SANITY 100%", 18, new Color(0.95f, 0.78f, 0.68f));
        sanitySlider = CreateSlider("SanityBar", panel.transform, new Color(0.75f, 0.12f, 0.16f));
        sanitySlider.interactable = false;

        shardLabel = CreateLabel("FableShardLabel", panel.transform, "FABLE SHARDS 0 / 3", 16, Color.white);
        modeIcon = CreateIcon("ModeIcon", panel.transform, new Vector2(42f, 42f));
        ApplyBloodlinesSprites(panel.transform);
        truthLabel = CreateLabel("TruthShardLabel", panel.transform, "FIND ALL 3 SOUL SHARDS", 16, new Color(0.95f, 0.82f, 0.34f));
        interactionLabel = CreateCenteredLabel(canvasObject.transform, "InteractionPrompt", "", 16, Color.white, new Vector2(400f, 36f), new Vector2(0f, -110f));
        interactionLabel.gameObject.SetActive(false);
        completionLabel = CreateCenteredLabel(canvasObject.transform, "ChapterCompletePrompt", "", 26, new Color(1f, 0.86f, 0.42f), new Vector2(1000f, 110f), new Vector2(0f, -210f));
        completionLabel.gameObject.SetActive(false);
        BuildDeathOverlay(canvasObject.transform);
    }

private void UpdateHud()
    {
        if (sanitySlider != null)
            sanitySlider.SetValueWithoutNotify(sanity);
        Image fillImage = sanitySlider == null ? null : sanitySlider.transform.Find("Background/Fill")?.GetComponent<Image>();
        if (fillImage != null)
            fillImage.fillAmount = sanity;
        if (modeIcon != null)
            modeIcon.sprite = readerMode ? readerHealthEmpty : characterHealthFull;
        if (sanityLabel != null)
            sanityLabel.text = "SANITY " + Mathf.RoundToInt(sanity * 100f) + "%";
        if (shardLabel != null)
            shardLabel.text = "SOUL SHARDS " + fableShardsCollected + " / " + Mathf.Max(1, fableShardGoal);
        if (truthLabel != null)
            truthLabel.text = truthShardCollected ? "CHAPTER 1  [ COMPLETE ]" : "FIND ALL 3 SOUL SHARDS";
    }
private Image CreateIcon(string objectName, Transform parent, Vector2 size)
    {
        GameObject iconObject = new GameObject(objectName);
        iconObject.transform.SetParent(parent, false);
        RectTransform rect = iconObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-18f, -18f);
        rect.sizeDelta = size;
        Image image = iconObject.AddComponent<Image>();
        image.preserveAspect = true;
        LayoutElement layout = iconObject.AddComponent<LayoutElement>();
        layout.minHeight = size.y;
        layout.preferredHeight = size.y;
        layout.minWidth = size.x;
        layout.preferredWidth = size.x;
        return image;
    }

private void ApplyBloodlinesSprites(Transform panel)
    {
        GameObject reader = GameObject.Find("Reader mode");
        GameObject character = GameObject.Find("Character Mode");
        Transform readerRoot = reader == null ? null : reader.transform;
        Transform characterRoot = character == null ? null : character.transform;
        SpriteRenderer[] sourceRenderers = FindObjectsOfType<SpriteRenderer>(true);
        for (int i = 0; i < sourceRenderers.Length; i++)
        {
            SpriteRenderer source = sourceRenderers[i];
            if (source == null || source.sprite == null)
                continue;
            string spriteName = source.sprite.name;
            if (spriteName.IndexOf("Round_empty", System.StringComparison.OrdinalIgnoreCase) >= 0)
                readerBarEmpty = source.sprite;
            else if (spriteName.IndexOf("Round_full", System.StringComparison.OrdinalIgnoreCase) >= 0)
                characterBarFull = source.sprite;
            else if (spriteName.IndexOf("diamond_empty", System.StringComparison.OrdinalIgnoreCase) >= 0)
                readerHealthEmpty = source.sprite;
            else if (spriteName.IndexOf("diamond_full", System.StringComparison.OrdinalIgnoreCase) >= 0)
                characterHealthFull = source.sprite;
            bool isSource = source.transform == readerRoot || source.transform == characterRoot;
            if (!isSource && readerRoot != null)
                isSource = source.transform.IsChildOf(readerRoot);
            if (!isSource && characterRoot != null)
                isSource = source.transform.IsChildOf(characterRoot);
            if (isSource)
                source.enabled = false;
        }

        Transform sanityBar = panel.Find("SanityBar");
        Transform sanityBackground = sanityBar == null ? null : sanityBar.Find("Background");
        Transform sanityFill = sanityBackground == null ? null : sanityBackground.Find("Fill");
        Image backgroundImage = sanityBackground == null ? null : sanityBackground.GetComponent<Image>();
        Image fillImage = sanityFill == null ? null : sanityFill.GetComponent<Image>();
        if (sanityBar != null)
        {
            LayoutElement barLayout = sanityBar.GetComponent<LayoutElement>();
            if (barLayout == null)
                barLayout = sanityBar.gameObject.AddComponent<LayoutElement>();
            barLayout.minHeight = 28f;
            barLayout.preferredHeight = 28f;
        }
        if (backgroundImage != null && readerBarEmpty != null)
        {
            backgroundImage.sprite = readerBarEmpty;
            backgroundImage.type = Image.Type.Simple;
            backgroundImage.preserveAspect = false;
            backgroundImage.color = Color.white;
        }
        if (fillImage != null && characterBarFull != null)
        {
            fillImage.sprite = characterBarFull;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = 0;
            fillImage.fillAmount = sanity;
            fillImage.color = Color.white;
        }
        if (modeIcon != null)
            modeIcon.sprite = readerMode ? readerHealthEmpty : characterHealthFull;
    }


    private GameObject CreatePanel(string objectName, Transform parent, Vector2 size, Vector2 anchoredPosition, Color color)
    {
        GameObject panel = new GameObject(objectName);
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        Image image = panel.AddComponent<Image>();
        image.color = color;
        return panel;
    }

    private TMP_Text CreateLabel(string objectName, Transform parent, string text, int fontSize, Color color)
    {
        GameObject labelObject = new GameObject(objectName);
        labelObject.transform.SetParent(parent, false);
        TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        if (label.font == null)
            label.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Left;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        LayoutElement layout = labelObject.AddComponent<LayoutElement>();
        layout.minHeight = fontSize + 8f;
        return label;
    }

private TMP_Text CreateCenteredLabel(Transform parent, string objectName, string text, int fontSize, Color color, Vector2 size, Vector2 anchoredPosition)
    {
        GameObject labelObject = new GameObject(objectName);
        labelObject.transform.SetParent(parent, false);
        RectTransform rect = labelObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        if (label.font == null)
            label.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.outlineWidth = 0.2f;
        label.outlineColor = Color.black;
        return label;
    }


    private Toggle CreateToggle(string objectName, Transform parent, string text)
    {
        GameObject toggleObject = new GameObject(objectName);
        toggleObject.transform.SetParent(parent, false);
        Toggle toggle = toggleObject.AddComponent<Toggle>();
        toggle.isOn = readerMode;
        LayoutElement layout = toggleObject.AddComponent<LayoutElement>();
        layout.minHeight = 30f;

        GameObject background = CreatePanel("Background", toggleObject.transform, new Vector2(28f, 28f), Vector2.zero, new Color(0.12f, 0.14f, 0.16f, 1f));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0f, 0.5f);
        backgroundRect.anchorMax = new Vector2(0f, 0.5f);
        backgroundRect.pivot = new Vector2(0f, 0.5f);
        backgroundRect.anchoredPosition = new Vector2(0f, 0f);
        toggle.graphic = CreatePanel("Checkmark", background.transform, new Vector2(16f, 16f), Vector2.zero, new Color(0.3f, 0.85f, 0.72f, 1f)).GetComponent<Image>();
        toggle.targetGraphic = background.GetComponent<Image>();

        TMP_Text label = CreateLabel("Label", toggleObject.transform, text, 15, new Color(0.82f, 0.86f, 0.86f));
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0.5f);
        labelRect.anchorMax = new Vector2(1f, 0.5f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.offsetMin = new Vector2(40f, -15f);
        labelRect.offsetMax = new Vector2(0f, 15f);
        return toggle;
    }

    private Slider CreateSlider(string objectName, Transform parent, Color fillColor)
    {
        GameObject sliderObject = new GameObject(objectName);
        sliderObject.transform.SetParent(parent, false);
        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = sanity;
        slider.direction = Slider.Direction.LeftToRight;
        LayoutElement layout = sliderObject.AddComponent<LayoutElement>();
        layout.minHeight = 18f;

        GameObject background = CreatePanel("Background", sliderObject.transform, new Vector2(0f, 14f), Vector2.zero, new Color(0.12f, 0.12f, 0.14f, 1f));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject fill = CreatePanel("Fill", background.transform, Vector2.zero, Vector2.zero, fillColor);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        slider.fillRect = fillRect;
        return slider;
    }
}
