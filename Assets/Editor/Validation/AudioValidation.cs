using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AudioValidation
{
    [MenuItem("Tools/Living Farm/Validate Audio")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run audio validation outside Play Mode.");

        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var audio = new SerializedObject(player.GetComponent<PlayerAudio>());
        var bank = audio.FindProperty("sounds").objectReferenceValue as FarmSounds;
        Check(bank && player.GetComponent<AudioListener>().enabled, "Player listener and sound bank");
        var property = new SerializedObject(bank).GetIterator();
        int effects = 0;
        while (property.NextVisible(true))
        {
            if (property.name != "clip") continue;
            CheckClip(property.objectReferenceValue as AudioClip, property.propertyPath);
            effects++;
        }
        Check(effects > 0, "Empty sound bank");

        var music = new SerializedObject(player.GetComponent<GameMusic>());
        var farm = music.FindProperty("farmMusic").objectReferenceValue as AudioClip;
        var ending = music.FindProperty("endingMusic").objectReferenceValue as AudioClip;
        CheckClip(farm, "farmMusic");
        CheckClip(ending, "endingMusic");
        Check(farm != ending, "Farm and ending music must be distinct");

        var steps = new SerializedObject(player.GetComponent<PlayerFootsteps>());
        foreach (string field in new[] { "dirtStep", "grassStep" })
            CheckClip(steps.FindProperty(field).objectReferenceValue as AudioClip, field);
        var tiles = steps.FindProperty("grassTiles");
        Check(tiles.arraySize > 0, "No grass surfaces");
        for (int i = 0; i < tiles.arraySize; i++)
            Check(tiles.GetArrayElementAtIndex(i).objectReferenceValue, "Missing grass tile");

        foreach (var entry in EditorBuildSettings.scenes.Where(s => s.enabled))
        {
            var scene = EditorSceneManager.OpenPreviewScene(entry.path);
            try
            {
                var roots = scene.GetRootGameObjects();
                var owners = roots.SelectMany(r => r.GetComponentsInChildren<PlayerAudio>()).ToArray();
                if (owners.Length == 0) continue;
                var listener = roots.SelectMany(r => r.GetComponentsInChildren<AudioListener>()).Single(l => l.enabled);
                Check(owners.Length == 1 && listener.gameObject == owners[0].gameObject, "Listener in " + entry.path);
                foreach (var animal in roots.SelectMany(r => r.GetComponentsInChildren<AnimalVoice>(true)))
                {
                    var source = animal.GetComponent<AudioSource>();
                    Check(source && source.enabled && !source.loop && !source.playOnAwake &&
                        source.spatialBlend > 0 && source.minDistance < source.maxDistance, animal.name);
                    CheckClip(source.clip, animal.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Debug.Log($"AUDIO_VALIDATION_OK: {effects} effects, music, footsteps and spatial audio.");
    }

    private static void CheckClip(AudioClip clip, string field) =>
        Check(clip && clip.samples > 0 && clip.length > 0, "Missing or empty clip: " + field);

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException("Audio: " + reason);
    }
}
