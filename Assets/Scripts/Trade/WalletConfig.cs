using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Wallet Config", fileName = "WalletConfig")]
public sealed class WalletConfig : ScriptableObject
{
    [Min(0)] public long startingBalance;
}
