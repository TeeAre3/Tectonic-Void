using UnityEngine;

[CreateAssetMenu(menuName = "Tectonic Void/Stabilize Icon Set", fileName = "StabilizeIcons")]
public class StabilizeIconSet : ScriptableObject
{
    [Header("Stabilization ritual key")]
    public Sprite stabilizeButton;
    public string stabilizeKeyName = "R";
    public string stabilizeLabel = "Stabilize";

    [Header("Directions")]
    public Sprite up;
    public Sprite down;
    public Sprite left;
    public Sprite right;

    [Header("Arrow")]
    public bool rotateUpSprite = false;

    public Sprite GetSprite(StabilizeDir dir)
    {
        if (rotateUpSprite) return up;

        switch (dir)
        {
            case StabilizeDir.Up: return up;
            case StabilizeDir.Down: return down;
            case StabilizeDir.Left: return left;
            default: return right;
        }
    }

    public float GetRotation(StabilizeDir dir)
    {
        if (!rotateUpSprite) return 0f;

        switch (dir)
        {
            case StabilizeDir.Right: return -90f;
            case StabilizeDir.Down: return 180f;
            case StabilizeDir.Left: return 90f;
            default: return 0f;
        }
    }
}