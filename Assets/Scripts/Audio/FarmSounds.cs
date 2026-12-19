using System;
using UnityEngine;

internal enum WorldSound
{
    Till, Sow, Water, Fertilize, Harvest, Chop, TreeFall, Mine, Hammer, RockBreak, BushBreak, Pickup, BarnRestored
}

[Serializable]
internal struct SoundEffect
{
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float volume;
    internal bool Audible => clip != null && volume > 0f;

    internal void Play(AudioSource source)
    {
        if (!Audible || source == null || !source.isActiveAndEnabled) return;
        source.clip = clip;
        source.volume = volume;
        source.Play();
    }
}

[CreateAssetMenu(menuName = "Living Farm/Farm Sounds")]
public sealed class FarmSounds : ScriptableObject
{
    [Header("Canh tác")]
    [SerializeField] private SoundEffect till;
    [SerializeField] private SoundEffect sow, water, fertilize, harvest;
    [Header("Khai thác")]
    [SerializeField] private SoundEffect chop;
    [SerializeField] private SoundEffect treeFall, mine, hammer, rockBreak, bushBreak;
    [Header("Thế giới")]
    [SerializeField] private SoundEffect pickup;
    [SerializeField] private SoundEffect barnRestored;
    [Header("Nhân vật")]
    [SerializeField] internal SoundEffect swing;
    [SerializeField] internal SoundEffect eat;
    [Header("Trong nhà")]
    [SerializeField] internal SoundEffect craft;
    [SerializeField] internal SoundEffect sleep;
    [Header("Giao diện")]
    [SerializeField] internal SoundEffect inventoryOpen;
    [SerializeField] internal SoundEffect journalTurn;

    internal SoundEffect At(WorldSound sound) => sound switch
    {
        WorldSound.Till => till,
        WorldSound.Sow => sow,
        WorldSound.Water => water,
        WorldSound.Fertilize => fertilize,
        WorldSound.Harvest => harvest,
        WorldSound.Chop => chop,
        WorldSound.TreeFall => treeFall,
        WorldSound.Mine => mine,
        WorldSound.Hammer => hammer,
        WorldSound.RockBreak => rockBreak,
        WorldSound.BushBreak => bushBreak,
        WorldSound.Pickup => pickup,
        WorldSound.BarnRestored => barnRestored,
        _ => throw new ArgumentOutOfRangeException(nameof(sound))
    };
}
