using System;
using UnityEngine.UIElements;

internal sealed class DialogueView : MenuView
{
    private readonly Label name, line;
    private readonly VisualElement portrait;
    private readonly Button listen;
    private readonly Action close;
    private NpcDialogue speaker;

    internal DialogueView(VisualElement root, Action close) : base(root)
    {
        this.close = close;
        name = root.Q<Label>("speaker-name");
        line = root.Q<Label>("dialogue-line");
        portrait = root.Q("speaker-portrait");
        listen = Listen("hear-story", HearStory);
        Listen("say-goodbye", close);
    }

    internal void Open(NpcDialogue npc, string playerName)
    {
        speaker = npc;
        speaker.Unavailable += close;
        speaker.SetTalking(true);
        name.text = speaker.SpeakerName;
        portrait.style.backgroundImage = new StyleBackground(speaker.Portrait);
        line.text = speaker.Greeting(playerName);
        listen.EnableInClassList("is-hidden", string.IsNullOrWhiteSpace(speaker.Story));
        SetOpen(true);
    }

    private void HearStory()
    {
        line.text = speaker.Story;
        listen.AddToClassList("is-hidden");
    }

    internal void Close()
    {
        if (speaker != null)
        {
            speaker.Unavailable -= close;
            speaker.SetTalking(false);
            speaker = null;
        }
        Hide();
    }

    public override void Dispose()
    {
        Close();
        base.Dispose();
    }
}
