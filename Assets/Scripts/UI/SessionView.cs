using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Video;

// Session.uxml sở hữu các màn hình. Presenter chỉ liên kết, chuyển trang và phản hồi thao tác.
internal sealed class SessionView : MenuView
{
    private readonly GameSession session;
    private readonly GameMusic music;
    private readonly Action<string> resume;
    private readonly VisualElement title, team, create, replace, pause, options, village;
    private readonly Image credits;
    private readonly VideoClip openingCredits;
    private readonly long firstFrameTimeoutMs;
    private static bool creditsShown;
    private VideoPlayer video;
    private IVisualElementScheduledItem firstFrameTimeout;
    private readonly Label message, profile, percent, musicPercent;
    private readonly TextField playerName, farmName;
    private readonly SliderInt volume, musicVolume;
    private readonly Button load, fullscreen, autosave;
    private VisualElement current;
    private bool full, auto;
    private float previousScale;
    private const string SaveError = "Không thể lưu trò chơi. Hãy kiểm tra dung lượng và quyền ghi.";

    // Mỗi lần chạy game, kể cả khi Editor tắt Domain Reload; không đặt lại khi nạp lại bản đồ.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCredits() => creditsShown = false;

    public SessionView(VisualElement root, GameSession session, VideoClip openingCredits,
        float firstFrameTimeoutSeconds, Action<string> resume, GameMusic music) : base(root)
    {
        this.session = session;
        this.music = music;
        this.openingCredits = openingCredits;
        firstFrameTimeoutMs = (long)TimeSpan.FromSeconds(firstFrameTimeoutSeconds).TotalMilliseconds;
        this.resume = resume;
        village = root.Q("village");
        credits = root.Q<Image>("credits-page");
        title = root.Q("title-page");
        team = root.Q("team-page");
        create = root.Q("create-page");
        replace = root.Q("replace-page");
        pause = root.Q("pause-page");
        options = root.Q("options-page");
        message = root.Q<Label>("session-message");
        profile = root.Q<Label>("current-farm");
        playerName = root.Q<TextField>("player-name");
        farmName = root.Q<TextField>("farm-name");
        playerName.maxLength = farmName.maxLength = session.ProfileNameLimit;
        volume = root.Q<SliderInt>("volume");
        percent = root.Q<Label>("percent");
        musicVolume = root.Q<SliderInt>("music-volume");
        musicPercent = root.Q<Label>("music-percent");
        volume.RegisterValueChangedCallback(VolumeChanged);
        musicVolume.RegisterValueChangedCallback(VolumeChanged);

        Listen("new-farm", () => Show(create));
        load = Listen("continue-farm", Continue);
        Listen("title-options", Options);
        Listen("title-credit", () => Show(team));
        Listen("back-credit", Back);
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
        if (!session.Started && !creditsShown)
        {
            creditsShown = true;
            PlayCredits();
            return;
        }
        Show(session.Started ? pause : title);
    }

    private void PlayCredits()
    {
        Show(credits);
        if (openingCredits == null)
        {
            VideoError(null, "Chưa gán video mở đầu.");
            return;
        }

        video = session.gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.clip = openingCredits;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        video.renderMode = VideoRenderMode.APIOnly;
        video.audioOutputMode = VideoAudioOutputMode.Direct;
        if (openingCredits.audioTrackCount > 0)
            video.SetDirectAudioVolume(0, GameOptions.Volume);

        video.errorReceived += VideoError;
        video.loopPointReached += FinishCredits;
        video.frameReady += FirstFrame;
        video.sendFrameReadyEvents = true;
        // Chỉ giới hạn thời gian chờ bộ giải mã, không giới hạn độ dài video.
        firstFrameTimeout = credits.schedule.Execute(() => VideoError(video, "Không nhận được khung hình đầu tiên."))
            .StartingIn(firstFrameTimeoutMs);
        video.Play();
    }

    private void FirstFrame(VideoPlayer source, long frame)
    {
        if (source != video || source.texture == null) return;
        firstFrameTimeout.Pause();
        source.sendFrameReadyEvents = false;
        credits.image = source.texture;
    }

    private void VideoError(VideoPlayer source, string reason)
    {
        Debug.LogWarning($"Không thể phát credit: {reason}", session);
        FinishCredits(source);
    }

    private void FinishCredits(VideoPlayer source)
    {
        if (source == video && IsOpen && current == credits) Show(title);
    }

    private void StopCredits()
    {
        firstFrameTimeout?.Pause();
        firstFrameTimeout = null;
        credits.image = null;
        if (video == null) return;
        video.errorReceived -= VideoError;
        video.loopPointReached -= FinishCredits;
        video.frameReady -= FirstFrame;
        video.Stop();
        UnityEngine.Object.Destroy(video);
        video = null;
    }

    private void Show(VisualElement page)
    {
        if (current == credits) StopCredits();
        if (current == options)
        {
            // Quay lại hoặc Escape huỷ nghe thử. Áp dụng đã lưu giá trị mới trước khi rời trang.
            AudioListener.volume = GameOptions.Volume;
            if (music != null) music.SetVolume(GameOptions.MusicVolume);
        }
        if (page == title && IsOpen && music != null) music.Play(isEnding: false);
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
        if (current == credits) Show(title);
        Time.timeScale = previousScale;
        Hide();
    }

    public override void Dispose()
    {
        Close();
        Show(title);
        volume.UnregisterValueChangedCallback(VolumeChanged);
        musicVolume.UnregisterValueChangedCallback(VolumeChanged);
        base.Dispose();
    }

    private void Begin()
    {
        if (!session.CanUseName(playerName.value) || !session.CanUseName(farmName.value))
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
        musicVolume.SetValueWithoutNotify(Mathf.RoundToInt(GameOptions.MusicVolume * 100));
        RefreshOptions();
        Show(options);
    }

    private void RefreshOptions()
    {
        fullscreen.text = full ? "Bật" : "Tắt";
        autosave.text = auto ? "Bật" : "Tắt";
        percent.text = $"{volume.value}%";
        musicPercent.text = $"{musicVolume.value}%";
    }

    private void VolumeChanged(ChangeEvent<int> change)
    {
        AudioListener.volume = volume.value / 100f;
        if (music != null) music.SetVolume(musicVolume.value / 100f);
        RefreshOptions();
    }

    private void Apply()
    {
        GameOptions.Save(volume.value / 100f, full, auto, musicVolume.value / 100f);
        Back();
        Message("Đã lưu tùy chọn.");
    }

    private void Message(string text)
    {
        message.text = text;
        message.EnableInClassList("is-hidden", string.IsNullOrEmpty(text));
    }
}
