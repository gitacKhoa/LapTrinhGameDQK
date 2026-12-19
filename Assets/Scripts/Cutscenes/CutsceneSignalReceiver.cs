using UnityEngine;
using UnityEngine.Timeline;

[DisallowMultipleComponent, RequireComponent(typeof(SignalReceiver))]
public sealed class CutsceneSignalReceiver : MonoBehaviour
{
    [System.Serializable]
    private struct Line
    {
        [SerializeField] internal string speaker;
        [SerializeField, TextArea(2, 4)] internal string text;
    }

    [SerializeField] private Line[] dialogue;
    [SerializeField] private ItemData gift;
    [SerializeField, Min(1)] private int count = 1;
    [SerializeField] private SpriteRenderer giftIcon;
    [SerializeField] private ParticleSystem sparkles;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip pickup;
    private CutsceneController controller;

    internal ItemData Gift => gift;
    internal int Count => count;
    internal bool Ready => gift != null && gift.icon != null && count > 0 &&
        InventoryCatalog.Instance != null && InventoryCatalog.Instance.GetItem(gift.id) == gift &&
        giftIcon && sparkles && effects && pickup && dialogue != null && dialogue.Length > 0;

    private void Awake() => controller = GetComponent<CutsceneController>();

    // Các UnityEvent trên SignalReceiver dùng chỉ số cố định để chỉnh thời điểm mà không đổi người nói.
    public void ShowLine(int index)
    {
        if (controller == null || !controller.Running) return;
        if ((uint)index >= dialogue.Length || string.IsNullOrWhiteSpace(dialogue[index].text))
        {
            Debug.LogError($"Thiếu lời thoại số {index} trong cutscene.", this);
            return;
        }
        var line = dialogue[index];
        controller.Speak(line.speaker, line.text);
    }

    public void PresentGift()
    {
        if (controller == null || !controller.GiveGift()) return;
        giftIcon.sprite = gift.icon;
        giftIcon.enabled = true;
        sparkles.Play();
        effects.PlayOneShot(pickup);
    }

    public void ClearGift()
    {
        if (giftIcon) giftIcon.enabled = false;
        if (sparkles) sparkles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
