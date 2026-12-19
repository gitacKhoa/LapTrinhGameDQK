using UnityEngine.UIElements;

internal sealed class CutsceneDialogueView
{
    private readonly VisualElement overlay, box, top, bottom, dim;
    private readonly Label speaker, line;

    internal CutsceneDialogueView(VisualElement overlay)
    {
        this.overlay = overlay;
        box = overlay.Q("cutscene-dialogue");
        speaker = box.Q<Label>("cutscene-speaker");
        line = box.Q<Label>("cutscene-line");
        dim = overlay.Q("cutscene-dim");
        top = overlay.Q("cinema-top");
        bottom = overlay.Q("cinema-bottom");
        SetLighting(0, 0);
        overlay.RemoveFromClassList("is-hidden");
    }

    internal void SetLighting(float bars, float shade)
    {
        top.style.opacity = bottom.style.opacity = bars;
        dim.style.opacity = shade;
    }

    internal void Show(string name, string text)
    {
        speaker.text = name;
        line.text = text;
        box.RemoveFromClassList("is-hidden");
    }

    internal void HideLine() => box.AddToClassList("is-hidden");

    internal void Close()
    {
        HideLine();
        overlay.AddToClassList("is-hidden");
    }
}
