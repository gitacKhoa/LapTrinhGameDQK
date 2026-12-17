using System;
using UnityEngine;

// Chỉ sao chép số dư khởi tạo. Không ghi số dư của người chơi vào asset dùng chung.
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class PlayerWallet : MonoBehaviour
{
    [SerializeField] private WalletConfig config;
    private bool changing;

    public long Balance { get; private set; }
    public event Action Changed;

    private void Awake()
    {
        if (config == null)
        {
            Debug.LogError("PlayerWallet: thiếu Wallet Config.", this);
            return;
        }
        Balance = Math.Max(0L, config.startingBalance);
    }

    public bool CanAfford(long amount) => amount >= 0 && amount <= Balance;
    public bool TrySpend(long amount) => amount > 0 && TryExchange(-amount, null);
    public bool TryCredit(long amount) => amount > 0 && TryExchange(amount, null);

    // Đổi số dư trước khi túi phát Changed để cả hai nhóm observer thấy cùng kết quả.
    // transfer phải là một thao tác nguyên lô: false nghĩa là chưa thay đổi món nào.
    internal bool TryExchange(long delta, Func<bool> transfer)
    {
        if (delta == 0 || delta < -Balance || delta > long.MaxValue - Balance) return false;
        return TrySetBalance(Balance + delta, transfer);
    }

    // Khi tải lại, túi đồ có thể khác dù số dư không đổi.
    internal bool TrySetBalance(long value, Func<bool> transfer)
    {
        if (changing || value < 0) return false;

        changing = true;
        try
        {
            long previous = Balance;
            Balance = value;
            if (transfer != null && !transfer())
            {
                Balance = previous;
                return false;
            }
            if (previous != value) Changed?.Invoke();
            return true;
        }
        finally { changing = false; }
    }
}
