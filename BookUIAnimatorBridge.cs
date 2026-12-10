using UnityEngine;

public class BookUIAnimatorBridge : MonoBehaviour
{
    public Animator bookAnimator;
    public Animator uiAnimator;
    public string openParameter = "Open";
    public string closeParameter = "Close";

    private bool wasBookEnabled;

    void Awake()
    {
        if (bookAnimator == null)
        {
            GameObject book = GameObject.Find("bookflipanimation");
            if (book != null) bookAnimator = book.GetComponent<Animator>();
        }

        if (uiAnimator == null) uiAnimator = GetComponent<Animator>();
        if (uiAnimator != null) uiAnimator.Play("Closed", 0, 1f);
        wasBookEnabled = bookAnimator != null && bookAnimator.enabled;
    }

    void Update()
    {
        if (bookAnimator == null || uiAnimator == null) return;

        bool bookIsOpen = bookAnimator.enabled;
        if (bookIsOpen == wasBookEnabled) return;

        if (bookIsOpen)
        {
            uiAnimator.ResetTrigger(closeParameter);
            uiAnimator.SetTrigger(openParameter);
        }

        wasBookEnabled = bookIsOpen;
    }
}