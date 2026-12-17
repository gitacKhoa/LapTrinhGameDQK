using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Session.uxml sở hữu các màn hình. Presenter chỉ liên kết, chuyển trang và phản hồi thao tác.
internal sealed class SessionView : MenuView
{
    private readonly GameSession session;
    private readonly Action<string> resume;
    private readonly VisualElement title, create, replace, pause, options, village;
    private readonly Label message, profile, percent;
    private readonly TextField playerName, farmName;
    private readonly SliderInt volume;
    private readonly Button load, fullscreen, autosave;
    private VisualElement current;
    private bool full, auto;
    private float previousScale;
    private const string SaveError = "Không thể lưu trò chơi. Hãy kiểm tra dung lượng và quyền ghi.";

    public SessionView(VisualElement root, GameSession session, Action<string> resume) : base(root)
    {
        this.session = session;
        this.resume = resume;
        village = root.Q("village");
        title = root.Q("title-page");
        create = root.Q("create-page");
        replace = root.Q("replace-page");
        pause = root.Q("pause-page");
        options = root.Q("options-page");
        message = root.Q<Label>("session-message");
        profile = root.Q<Label>("current-farm");
        playerName = root.Q<TextField>("player-name");
        farmName = root.Q<TextField>("farm-name");
        volume = root.Q<SliderInt>("volume");
        percent = root.Q<Label>("percent");
        volume.RegisterValueChangedCallback(VolumeChanged);

        Listen("new-farm", () => Show(create));
        load = Listen("continue-farm", Continue);
        Listen("title-options", Options);
        Listen("quit", Quit);
        Listen("cancel-create", Back);
        Listen("begin", Begin);
        Listen("keep-save", Back);
        Listen("replace-save", StartNew);
        Listen("resume", Back);
        Listen("save", () => Message(session.Save() ? "Đã lưu trò chơi." : SaveError));
        Listen("pause-options", Options);
        Listen("return-title", ReturnToTitle);
        Listen("cancel-options", Back);
        Listen("apply-options", Apply);
        fullscreen = Listen("fullscreen", () => { full = !full; RefreshOptions(); });
        autosave = Listen("autosave", () => { auto = !auto; RefreshOptions(); });
    }

    public void Open()
    {
        if (IsOpen) return;
        previousScale = Time.timeScale;
        Time.timeScale = 0f;
        SetOpen(true);
        village.EnableInClassList("is-hidden", session.Started);
        if (session.Started)
            profile.text = $"{session.FarmName}\n{session.PlayerName}";
        else load.SetEnabled(session.HasSave);
        Show(session.Started ? pause : title);
    }

    private void Show(VisualElement page)
    {
        (current ?? title).AddToClassList("is-hidden");
        current = page;
        current.RemoveFromClassList("is-hidden");
        Message(null);
    }

    public void Back()
    {
        if (current == pause) resume(null);
        else if (current == replace) Show(create);
        else if (current != title) Show(session.Started ? pause : title);
    }

    public void Close()
    {
        if (!IsOpen) return;
        Time.timeScale = previousScale;
        Hide();
    }

    public override void Dispose()
    {
        Close();
        Show(title);
        volume.UnregisterValueChangedCallback(VolumeChanged);
        base.Dispose();
    }

    private void Begin()
    {
        if (!GameSnapshot.ValidName(playerName.value) || !GameSnapshot.ValidName(farmName.value))
        {
            Message("Hãy nhập cả hai tên, không dùng ký tự < hoặc >.");
            return;
        }
        if (session.HasSave) Show(replace);
        else StartNew();
    }

    private void StartNew()
    {
        if (session.StartNew(playerName.value, farmName.value)) resume("Đã lưu nông trại mới.");
        else Message(SaveError);
    }

    private void Continue()
    {
        if (session.Continue(out bool backup))
            resume(backup ? "Đã khôi phục từ bản dự phòng." : $"Đã tải {session.FarmName}");
        else Message("Không đọc được bản lưu hoặc dữ liệu không phù hợp với bản đồ này.");
    }

    private void ReturnToTitle()
    {
        if (!session.Save()) { Message(SaveError); return; }
        // Nạp lại bản đồ để Chơi mới luôn dùng trạng thái gốc, kể cả khi thử scene ngoài build.
        var scene = session.gameObject.scene;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
            new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Options()
    {
        full = GameOptions.Fullscreen;
        auto = GameOptions.AutoSave;
        volume.SetValueWithoutNotify(Mathf.RoundToInt(GameOptions.Volume * 100));
        RefreshOptions();
        Show(options);
    }

    private void RefreshOptions()
    {
        fullscreen.text = full ? "Bật" : "Tắt";
        autosave.text = auto ? "Bật" : "Tắt";
        percent.text = $"{volume.value}%";
    }

    private void VolumeChanged(ChangeEvent<int> change) => RefreshOptions();

    private void Apply()
    {
        GameOptions.Save(volume.value / 100f, full, auto);
        Back();
        Message("Đã lưu tùy chọn.");
    }

    private void Message(string text)
    {
        message.text = text;
        message.EnableInClassList("is-hidden", string.IsNullOrEmpty(text));
    }
}
