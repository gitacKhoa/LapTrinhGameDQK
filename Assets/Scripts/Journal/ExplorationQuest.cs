using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Journal/Exploration Quest")]
public sealed class ExplorationQuest : JournalQuest
{
    public override JournalLine Line => JournalLine.Exploration;
    public JournalTarget target;

    public override bool Matches(in JournalEvent signal) =>
        target != null && signal.Area == target;

    // TODO: khi có bản đồ mới, thêm vùng khám phá sâu và cơ chế nhận thưởng riêng
    // để mở hai loại hạt đặc biệt. Hiện trang khám phá không cấp vật phẩm hay mở khóa.
}
