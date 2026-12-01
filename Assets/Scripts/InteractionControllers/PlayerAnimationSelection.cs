// Lưu animation đang chọn để xem thử và quản lý thứ tự chuyển tới hoặc lùi bằng phím 1 và 2.

using System;
using UnityEngine;
using Anim = CharacterAnimDriver.Anim;

[Serializable]
public sealed class PlayerAnimationSelection
{
    enum Choice
    {
        Hoe = (int)Anim.Hoe, Water = (int)Anim.Water, Harvest = (int)Anim.Harvest,
        Chop = (int)Anim.Chop, Mine = (int)Anim.Mine,
        CarryIdle = (int)Anim.CarryIdle, CarryWalk = (int)Anim.CarryWalk
    }

    static readonly Choice[] choices = (Choice[])Enum.GetValues(typeof(Choice));
    [SerializeField] Choice selected = Choice.Hoe;
    public Anim Current => (Anim)selected;

    public void Cycle(int direction)
    {
        int index = Array.IndexOf(choices, selected);
        selected = choices[(index + direction + choices.Length) % choices.Length];
    }
}
