using UnityEngine;
using TMPro;
using System.Collections;

public class TitleGlitch : MonoBehaviour
{
    private RectTransform rect;
    private TMP_Text tmpText;
    private Vector2 originalPos;
    private Color originalColor;

    public float glitchInterval = 3f;
    public float glitchStrength = 15f;
    public Color glitchColor = new Color(0.55f, 0f, 0f);
    [Range(0f, 1f)] public float bigGlitchChance = 0.25f;

    void Start()
    {
        rect = GetComponent<RectTransform>();
        tmpText = GetComponent<TMP_Text>();
        originalPos = rect.anchoredPosition;
        originalColor = tmpText.color;
        InvokeRepeating(nameof(DoGlitch), glitchInterval, glitchInterval);
    }

    void DoGlitch() => StartCoroutine(GlitchBurst());

    IEnumerator GlitchBurst()
    {
        bool bigGlitch = Random.value < bigGlitchChance;
        int flickers = bigGlitch ? 6 : 3;

        for (int i = 0; i < flickers; i++)
        {
            rect.anchoredPosition = originalPos + new Vector2(
                Random.Range(-glitchStrength, glitchStrength),
                Random.Range(-glitchStrength, glitchStrength));

            tmpText.color = Random.value < 0.5f ? glitchColor : originalColor;

            if (Random.value < 0.2f)
                tmpText.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.1f);

            yield return new WaitForSeconds(0.04f);
        }

        rect.anchoredPosition = originalPos;
        tmpText.color = originalColor;
    }
}
