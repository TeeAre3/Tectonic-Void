using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class StabilizePanel : MonoBehaviour
{
    [Header("Icons")]
    [SerializeField] private StabilizeIconSet keyboardIcons;
    [SerializeField] private StabilizeIconSet gamepadIcons;

    [Header("Hint (before ritual)")]
    [SerializeField] private GameObject hintGroup;
    [SerializeField] private Image hintIcon;
    [SerializeField] private TMP_Text hintLabel;

    [Header("Ritual")]
    [SerializeField] private GameObject ritualGroup;
    [SerializeField] private RectTransform slotsRoot;
    [SerializeField] private ArrowSlot slotPrefab;

    [Header("Animation")]
    [SerializeField] private float fadeSpeed = 8f;
    [SerializeField] private float wrongFlashTime = 0.2f;

    private CanvasGroup group;
    private Stabilizer stabilizer;
    private readonly List<ArrowSlot> slots = new List<ArrowSlot>();

    private StabilizeDir[] sequence;
    private int progress;
    private float targetAlpha;
    private float wrongUntil;
    private bool ritualActive;
    private bool hintVisible;

    private StabilizeIconSet CurrentSet =>
        InputSchemeTracker.Current == InputScheme.Gamepad ? gamepadIcons : keyboardIcons;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        hintGroup.SetActive(false);
        ritualGroup.SetActive(false);
    }

    [System.Obsolete]
    private void Start()
    {
        stabilizer = FindFirstObjectByType<Stabilizer>();
        if (stabilizer != null)
        {
            stabilizer.HintChanged += OnHint;
            stabilizer.SequenceStarted += OnSequenceStarted;
            stabilizer.ProgressChanged += OnProgress;
            stabilizer.WrongInput += OnWrong;
            stabilizer.Ended += OnEnded;
        }

        InputSchemeTracker.Changed += OnSchemeChanged;
    }

    private void OnDestroy()
    {
        if (stabilizer != null)
        {
            stabilizer.HintChanged -= OnHint;
            stabilizer.SequenceStarted -= OnSequenceStarted;
            stabilizer.ProgressChanged -= OnProgress;
            stabilizer.WrongInput -= OnWrong;
            stabilizer.Ended -= OnEnded;
        }

        InputSchemeTracker.Changed -= OnSchemeChanged;
    }

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);

        if (wrongUntil > 0f && Time.unscaledTime >= wrongUntil)
        {
            wrongUntil = 0f;
            ApplySlotStates(false);
        }
    }

    private void OnHint(bool visible)
    {
        hintVisible = visible;
        Refresh();
    }

    private void OnSequenceStarted(StabilizeDir[] seq)
    {
        sequence = seq;
        progress = 0;
        ritualActive = true;
        BuildSlots();
        Refresh();
    }

    private void OnProgress(int index)
    {
        progress = index;
        ApplySlotStates(false);
    }

    private void OnWrong()
    {
        wrongUntil = Time.unscaledTime + wrongFlashTime;
        ApplySlotStates(true);
    }

    private void OnEnded(bool success)
    {
        ritualActive = false;
        Refresh();
    }

    private void OnSchemeChanged(InputScheme scheme)
    {
        if (ritualActive) BuildSlots();
        Refresh();
    }

    private void Refresh()
    {
        bool showRitual = ritualActive;
        bool showHint = hintVisible && !ritualActive;

        ritualGroup.SetActive(showRitual);
        hintGroup.SetActive(showHint);
        targetAlpha = (showRitual || showHint) ? 1f : 0f;

        StabilizeIconSet set = CurrentSet;
        if (showHint && set != null)
        {
            bool hasSprite = set.stabilizeButton != null;
            hintIcon.sprite = set.stabilizeButton;
            hintIcon.enabled = hasSprite;
            hintLabel.text = hasSprite
                ? set.stabilizeLabel
                : $"[{set.stabilizeKeyName}] {set.stabilizeLabel}";
        }
    }

    private void BuildSlots()
    {
        foreach (ArrowSlot s in slots)
            if (s != null) Destroy(s.gameObject);
        slots.Clear();

        if (sequence == null) return;

        for (int i = 0; i < sequence.Length; i++)
        {
            ArrowSlot slot = Instantiate(slotPrefab, slotsRoot);
            slot.Setup(sequence[i], CurrentSet);
            slots.Add(slot);
        }

        ApplySlotStates(false);
    }

    private void ApplySlotStates(bool wrong)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            ArrowSlot.State state = wrong ? ArrowSlot.State.Wrong
                : i < progress ? ArrowSlot.State.Done
                : i == progress ? ArrowSlot.State.Current
                : ArrowSlot.State.Pending;

            slots[i].SetState(state);
        }
    }
}