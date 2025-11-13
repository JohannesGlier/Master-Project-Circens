using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class AudioSettingsData
{
    // Sounds
    public float masterVolume;
    public float musicVolume;
    public float soundEffectsVolume;
    public float interfaceSoundsVolume;
    public bool soundsOn;

    public AudioSettingsData(float masterVolume, float musicVolume, float soundEffectsVolume, float interfaceSoundsVolume, bool soundsOn)
    {
        this.masterVolume = masterVolume;
        this.musicVolume = musicVolume;
        this.soundEffectsVolume = soundEffectsVolume;
        this.interfaceSoundsVolume = interfaceSoundsVolume;
        this.soundsOn = soundsOn;
    }
}
