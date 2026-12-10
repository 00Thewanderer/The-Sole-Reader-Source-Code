using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles interacting with the book on the table:
///  - Shows a "Press E to interact" prompt when the player is near.
///  - Press E to open: plays the 3D book flip animation AND fades in the BookUi (two pages).
///  - Press E again to close: fades out the BookUi AND closes the 3D book.
///
/// The BookUi fade is driven every frame in Update() toward a target alpha (reliable),
/// not via the UI animator or coroutines, so it always works.
/// </summary>
public class BookInteraction : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The 3D book flip model's Animator (bookflipanimation).")]
    public Animator bookAnimator;
    [Tooltip("CanvasGroup on the BookUi (the two pages). Faded in/out in code.")]
    public CanvasGroup uiCanvasGroup;
    [Tooltip("The player transform (auto-found by tag 'Player' if left empty).")]
    public Transform player;
    [Tooltip("UI GameObject holding the 'Press E to interact' prompt.")]
    public GameObject promptUI;
    [Tooltip("Button that enters Chapter One after the book is opened.")]
    public Button enterStorybookButton;
    public string storyScene = "ChapterOne";

    [Header("Book Animator States")]
    [Tooltip("State name in the book's Animator that plays the OPEN flip animation.")]
    public string bookOpenState = "OpenState";
    [Tooltip("State name in the book's Animator for the CLOSED/idle pose.")]
    public string bookIdleState = "Idle";

    [Header("Settings")]
    [Tooltip("How close (in world units) the player must be to interact.")]
    public float interactDistance = 700f;
    [Tooltip("How fast the BookUi fades in/out (alpha per second).")]
    public float fadeSpeed = 2.5f;
    [Tooltip("Delay before the pages start appearing, letting the book open first.")]
    public float uiOpenDelay = 0.3f;

    private bool isOpen = false;
    private float targetAlpha = 0f;
    private float openTimer = 0f;
    private bool isLoadingStory;

void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (enterStorybookButton == null)
        {
            GameObject buttonObject = GameObject.Find("EnterStorybookButton");
            if (buttonObject != null)
                enterStorybookButton = buttonObject.GetComponent<Button>();
        }

        if (enterStorybookButton != null)
        {
            enterStorybookButton.onClick.RemoveListener(EnterStorybook);
            enterStorybookButton.onClick.AddListener(EnterStorybook);
        }
        else
        {
            Debug.LogError("BookInteraction could not find the EnterStorybookButton.", this);
        }

        if (uiCanvasGroup != null)
        {
            uiCanvasGroup.alpha = 0f;
            uiCanvasGroup.blocksRaycasts = false;
            uiCanvasGroup.interactable = false;
        }
        targetAlpha = 0f;

        if (bookAnimator != null) bookAnimator.Play(bookIdleState, 0, 0f);
        if (promptUI != null) promptUI.SetActive(false);
    }

void Update()
    {
        if (isLoadingStory)
            return;

        Keyboard keyboard = Keyboard.current;
        if (player != null)
        {
            float dist = Vector3.Distance(player.position, transform.position);
            bool inRange = dist <= interactDistance;

            if (promptUI != null)
                promptUI.SetActive(inRange && !isOpen);

            bool ePressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            if (ePressed && (inRange || isOpen))
            {
                if (!isOpen) Open();
                else Close();
            }
        }

        bool enterPressed = keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
        if (isOpen && enterPressed)
            EnterStorybook();

        if (uiCanvasGroup != null)
        {
            float effectiveTarget = targetAlpha;
            if (isOpen && openTimer > 0f)
            {
                openTimer -= Time.deltaTime;
                effectiveTarget = 0f;
            }

            uiCanvasGroup.alpha = Mathf.MoveTowards(uiCanvasGroup.alpha, effectiveTarget, fadeSpeed * Time.deltaTime);
        }
    }

    void Open()
    {
        isOpen = true;
        openTimer = uiOpenDelay;
        targetAlpha = 1f;

        if (bookAnimator != null) bookAnimator.Play(bookOpenState, 0, 0f);
        if (promptUI != null) promptUI.SetActive(false);
        if (uiCanvasGroup != null)
        {
            uiCanvasGroup.blocksRaycasts = true;
            uiCanvasGroup.interactable = true;
        }
    }

    void Close()
    {
        isOpen = false;
        openTimer = 0f;
        targetAlpha = 0f;

        if (uiCanvasGroup != null)
        {
            uiCanvasGroup.blocksRaycasts = false;
            uiCanvasGroup.interactable = false;
        }
        if (bookAnimator != null) bookAnimator.Play(bookIdleState, 0, 0f);
    }


public void EnterStorybook()
    {
        if (!isOpen || isLoadingStory)
            return;

        if (string.IsNullOrWhiteSpace(storyScene))
        {
            Debug.LogError("BookInteraction has no destination scene assigned.", this);
            return;
        }

        isLoadingStory = true;
        if (promptUI != null)
            promptUI.SetActive(false);
        if (enterStorybookButton != null)
            enterStorybookButton.interactable = false;

        SceneManager.LoadScene(storyScene);
    }
}
