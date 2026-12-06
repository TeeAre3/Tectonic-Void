using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArrowSlot : MonoBehaviour
{
    public enum State { Pending, Current, Done, Wrong }

    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text fallback;

    [Header("Kolory")]
    [SerializeField] private Color pendingColor = new Color(1f, 1f, 1f, 0.45f);
    [SerializeField] private Color currentColor = new Color(1f, 0.93f, 0.2f, 1f);
    [SerializeField] private Color doneColor = new Color(0.33f, 1f, 0.33f, 1f);
    [SerializeField] private Color wrongColor = new Color(1f, 0.2f, 0.2f, 1f);
    [SerializeField] private float currentScale = 1.25f;

    public void Setup(StabilizeDir dir, StabilizeIconSet set)
    {
        Sprite sprite = set != null ? set.GetSprite(dir) : null;

        icon.sprite = sprite;
        icon.enabled = sprite != null;
        icon.rectTransform.localRotation =
            Quaternion.Euler(0f, 0f, set != null ? set.GetRotation(dir) : 0f);

        fallback.gameObject.SetActive(sprite == null);
        fallback.text = dir switch
        {
            StabilizeDir.Up => "^",
            StabilizeDir.Down => "v",
            StabilizeDir.Left => "<",
            _ => ">"
        };
    }

    public void SetState(State state)
    {
        Color c = state switch
        {
            State.Current => currentColor,
            State.Done => doneColor,
            State.Wrong => wrongColor,
            _ => pendingColor
        };

        icon.color = c;
        fallback.color = c;
        transform.localScale = Vector3.one * (state == State.Current ? currentScale : 1f);
    }
}