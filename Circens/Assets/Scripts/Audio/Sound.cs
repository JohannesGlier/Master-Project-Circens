using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Sound
{
    public string name;

    public AudioClip[] clips;
    
    public bool loop;
    public bool spatial;

    [Range(0f, 1f)]
    public float volume;

    [Range(.1f, 3f)]
    public float pitch;
    
    [Range(0, 10)]
    public float minDistance;

    [Range(10, 100)]
    public float maxDistance;

    public float spread;

    [HideInInspector]
    public AudioSource source;
}
