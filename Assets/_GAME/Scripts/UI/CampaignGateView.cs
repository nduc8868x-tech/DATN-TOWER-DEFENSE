using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampaignGateView : MonoBehaviour
{
    [SerializeField] private RectTransform leftDoor;
    [SerializeField] private RectTransform rightDoor;
    [SerializeField] private CanvasGroup seal;

    public IEnumerator Close()
    {
        Canvas.ForceUpdateCanvases();
        yield return Move(0f, 1f, .34f);
    }

    public IEnumerator Open() => Move(1f, 0f, .39f);

    private IEnumerator Move(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            SetClosure(Mathf.SmoothStep(from, to, elapsed / duration));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        SetClosure(to);
    }

    private void SetClosure(float closure)
    {
        leftDoor.anchoredPosition = Vector2.left * (leftDoor.rect.width + 2f) * (1f - closure);
        rightDoor.anchoredPosition = Vector2.right * (rightDoor.rect.width + 2f) * (1f - closure);
        seal.alpha = Mathf.InverseLerp(.78f, 1f, closure);
    }
}
