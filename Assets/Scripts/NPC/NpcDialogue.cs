using System;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(NPCWander))]
public sealed class NpcDialogue : MonoBehaviour, IInteractable
{
    [SerializeField] private string speakerName;
    [SerializeField] private Sprite portrait;
    [SerializeField, TextArea] private string greeting;
    [SerializeField, TextArea] private string story;
    private NPCWander wander;

    internal string SpeakerName => speakerName;
    internal Sprite Portrait => portrait;
    internal string Greeting(string playerName) => greeting.Replace("{player}", playerName);
    internal string Story => story;
    internal event Action Unavailable;

    private void Awake() => wander = GetComponent<NPCWander>();
    private void OnDisable() => Unavailable?.Invoke();

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && player.isActiveAndEnabled && !player.IsBusy &&
        !player.IsExhausted && player.gameObject.scene == gameObject.scene;

    public void Interact(PlayerController player)
    {
        if (CanInteract(player) && player.TryGetComponent<PlayerInteraction>(out var interaction))
            interaction.RequestDialogue(this);
    }

    internal void SetTalking(bool talking) => wander.SetTalking(talking);
}
