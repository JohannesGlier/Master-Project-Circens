using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    // SINGLETON
    public static AudioManager Instance;

    // INSPECTOR VARIABLES
    public Sound[] themes;
    public Sound[] sounds;
    public Sound[] interfaceSounds;

    // PUBLIC VARIABLES (HIDDEN)
    [HideInInspector]
    public float masterVolume = 100;
    [HideInInspector]
    public float musicVolume = 0.5f;
    [HideInInspector]
    public float soundEffectVolume = 0.6f;
    [HideInInspector]
    public float interfaceSoundVolume = 0.6f;
    [HideInInspector]
    public bool soundsOn = true;

    // DICTIONARIES 
    private Dictionary<string, GameObject> loopedSounds = new Dictionary<string, GameObject>();             // key/string = (Audioclip name + playerID), value/GameObject = Sound Object 
    private Dictionary<string, GameObject> playersWithLoopedSounds = new Dictionary<string, GameObject>();  // key/string = (Audioclip name + playerID), value/GameObject = Sound Object
    private Dictionary<string, GameObject> loopedBaseSounds = new Dictionary<string, GameObject>();         // key/string = (Audioclip name + baseID), value/GameObject = Sound Object

    // PRIVATE VARIABLES
    private bool isClient = false;
    private bool switchedScene = false;
    private float stopMenuThemePosition;
    private AudioSource menuTheme;
    private Transform soundsParent;



    // ****** UNITY METHODS ******

    private void Start()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        foreach (Sound s in themes)
        {
            s.source = gameObject.AddComponent<AudioSource>();
            s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];

            s.source.volume = SettingsManager.Instance.audioSettingsData.musicVolume * (SettingsManager.Instance.audioSettingsData.masterVolume / 100.0f);
            s.source.pitch = s.pitch;
            s.source.loop = s.loop;
        }

        Configuration config = GameObject.Find("Configuration").GetComponent<Configuration>();

        if (config.buildType == BuildType.LOCAL_CLIENT || config.buildType == BuildType.REMOTE_CLIENT)
        {
            isClient = true;

            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;

            Play("Menu_Theme");
        }

        DontDestroyOnLoad(this.gameObject);

        SetAudioSettingsData(SettingsManager.Instance.audioSettingsData.masterVolume, SettingsManager.Instance.audioSettingsData.musicVolume, SettingsManager.Instance.audioSettingsData.soundEffectsVolume, SettingsManager.Instance.audioSettingsData.interfaceSoundsVolume, SettingsManager.Instance.audioSettingsData.soundsOn);
    }

    private void OnDisable()
    {
        if (isClient)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }
    }

    private void Update()
    {
        if (loopedSounds.Count > 0)
        {
            foreach (KeyValuePair<string, GameObject> loopedSound in loopedSounds)
            {
                foreach(KeyValuePair<string, GameObject> playersWithLoopedSound in playersWithLoopedSounds)
                {
                    if(loopedSound.Key == playersWithLoopedSound.Key)
                    {
                        if(loopedSound.Value != null && playersWithLoopedSounds.Values != null)
                            loopedSound.Value.transform.position = playersWithLoopedSound.Value.transform.Find("Collider").transform.position;
                    }
                }
            }
        }

        if (switchedScene)
        {
            if(menuTheme.time >= stopMenuThemePosition || menuTheme.time < 0.5f)
            {
                menuTheme.Stop();
                switchedScene = false;
                PlayWithoutFading("Battle_Theme");
            }
        }
    }



    // ****** BUTTON-CLICK METHODS ******

    public void On_Button_Click()
    {
        Sound s = FindInterfaceSoundByName("Button_Click");

        GameObject soundGameObject = new GameObject("Sound");
        soundGameObject.transform.parent = soundsParent;
        s.source = soundGameObject.AddComponent<AudioSource>();

        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();

        Destroy(soundGameObject, s.source.clip.length);
    }

    public void On_Button_Back()
    {
        Sound s = FindInterfaceSoundByName("Button_Back");

        GameObject soundGameObject = new GameObject("Sound");
        soundGameObject.transform.parent = soundsParent;
        s.source = soundGameObject.AddComponent<AudioSource>();

        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();

        Destroy(soundGameObject, s.source.clip.length);
    }



    // ****** AUDIO METHODS ******

    
    // *** LOOP SOUNDS ***

    public void PlayLoopSound(string audioName, Vector3 position, uint playerID)
    {
        string id = audioName + playerID.ToString();

        if (!loopedSounds.ContainsKey(id))
        {
            Sound s = FindSoundByName(audioName);

            GameObject soundGameObject = new GameObject("Sound");
            soundGameObject.transform.parent = soundsParent;
            soundGameObject.transform.position = position;
            s.source = soundGameObject.AddComponent<AudioSource>();
            s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
            s.source.volume = s.volume * (masterVolume / 100.0f);
            s.source.pitch = s.pitch;
            s.source.loop = s.loop;

            if (s.spatial)
            {
                s.source.rolloffMode = AudioRolloffMode.Linear;
                s.source.spatialBlend = 1;
                s.source.minDistance = s.minDistance;
                s.source.maxDistance = s.maxDistance;
                s.source.dopplerLevel = 0;
                s.source.spread = s.spread;
            }

            if (!soundsOn)
                s.source.mute = true;

            s.source.Play();
            loopedSounds.Add(id, soundGameObject);
            playersWithLoopedSounds.Add(id, FindPlayer(playerID));

            if(audioName != "Hook")
                Destroy(soundGameObject, 20);
        }
    }

    public void PlayLoopBaseSound(string audioName, Vector3 position, uint baseID, float percentage)
    {
        string id = audioName + baseID.ToString();

        if (!loopedBaseSounds.ContainsKey(id))
        {
            Sound s = FindSoundByName(audioName);

            GameObject soundGameObject = new GameObject("Sound");
            soundGameObject.transform.parent = soundsParent;
            soundGameObject.transform.position = position;
            s.source = soundGameObject.AddComponent<AudioSource>();
            s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
            s.source.volume = s.volume * (masterVolume / 100.0f);
            s.source.pitch = s.pitch;
            s.source.loop = false;

            if (s.spatial)
            {
                s.source.rolloffMode = AudioRolloffMode.Linear;
                s.source.spatialBlend = 0.5f;
                s.source.minDistance = s.minDistance;
                s.source.maxDistance = s.maxDistance;
                s.source.dopplerLevel = 0;
                s.source.spread = s.spread;
            }

            if (!soundsOn)
                s.source.mute = true;

            if (percentage <= 0)
                s.source.time = 0;
            else
                s.source.time = Mathf.Min(s.source.clip.length * percentage, s.source.clip.length - 0.01f);

            //s.source.time = s.source.clip.length * percentage;
            s.source.Play();
            loopedBaseSounds.Add(id, soundGameObject);
        }
        else
        {
            GameObject soundObject = null;

            if (loopedBaseSounds.ContainsKey(id))
            {
                soundObject = loopedBaseSounds[id];
                if(soundObject != null)
                    soundObject.GetComponent<AudioSource>().Play();
            }
        }
    }

    public void PlayLoopSoundForMe(string audioName, Vector3 position, uint playerID)
    {
        string id = audioName + playerID.ToString();

        if (!loopedSounds.ContainsKey(id))
        {
            Sound s = FindSoundByName(audioName);

            GameObject soundGameObject = new GameObject("Sound");
            soundGameObject.transform.parent = soundsParent;
            soundGameObject.transform.position = position;
            s.source = soundGameObject.AddComponent<AudioSource>();
            s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
            s.source.volume = s.volume * (masterVolume / 100.0f);
            s.source.pitch = s.pitch;
            s.source.loop = s.loop;

            if (!soundsOn)
                s.source.mute = true;

            s.source.Play();
            loopedSounds.Add(id, soundGameObject);
            playersWithLoopedSounds.Add(id, FindPlayer(playerID));

            if (audioName != "Hook")
                Destroy(soundGameObject, 20);
        }
    }


    public void DeleteLoopSound(string audioName, uint playerID)
    {
        string id = audioName + playerID.ToString();

        GameObject soundObject = null;

        if (loopedSounds.ContainsKey(id))
            soundObject = loopedSounds[id];
        else
            return;

        if (soundObject != null)
        {
            soundObject.GetComponent<AudioSource>().Stop();

            Destroy(soundObject);
            loopedSounds.Remove(id);
            playersWithLoopedSounds.Remove(id);
        }
        else
        {
            loopedSounds.Remove(id);
            playersWithLoopedSounds.Remove(id);
        }
    }

    public void DeleteLoopBaseSound(string audioName, uint baseID)
    {
        string id = audioName + baseID.ToString();

        GameObject soundObject = null;

        if (loopedBaseSounds.ContainsKey(id))
            soundObject = loopedBaseSounds[id];
        else
            return;

        if (soundObject != null)
        {
            soundObject.GetComponent<AudioSource>().Stop();

            Destroy(soundObject);
            loopedBaseSounds.Remove(id);
        }
        else
        {
            loopedBaseSounds.Remove(id);
        }
    }

    public void StopLoopBaseSound(string audioName, uint baseID)
    {
        string id = audioName + baseID.ToString();

        GameObject soundObject = null;

        if (loopedBaseSounds.ContainsKey(id))
        {
            soundObject = loopedBaseSounds[id];
            if(soundObject != null)
                soundObject.GetComponent<AudioSource>().Pause();
        }
    }


    // *** SINGLE SOUNDS ***

    public void PlaySound(string audioName, Vector3 position)
    {
        Sound s = FindSoundByName(audioName);

        GameObject soundGameObject = new GameObject("Sound");
        soundGameObject.transform.parent = soundsParent;
        soundGameObject.transform.position = position;
        s.source = soundGameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume/100.0f);
        s.source.pitch = s.pitch;
        s.source.loop = s.loop;

        if (s.spatial)
        {
            s.source.rolloffMode = AudioRolloffMode.Linear;
            s.source.spatialBlend = 1;
            s.source.minDistance = s.minDistance;
            s.source.maxDistance = s.maxDistance;
            s.source.dopplerLevel = 0;
            s.source.spread = s.spread;
        }

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();

        Destroy(soundGameObject, s.source.clip.length);
    }

    public void PlaySoundForMe(string audioName, Vector3 position)
    {
        Sound s = FindSoundByName(audioName);

        GameObject soundGameObject = new GameObject("Sound");
        soundGameObject.transform.parent = soundsParent;
        soundGameObject.transform.position = position;
        s.source = soundGameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;
        s.source.loop = s.loop;

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();

        Destroy(soundGameObject, s.source.clip.length);
    }

    public void PlaySound(string audioName, Vector3 position, float duration)
    {
        Sound s = FindSoundByName(audioName);

        GameObject soundGameObject = new GameObject("Sound");
        soundGameObject.transform.parent = soundsParent;
        soundGameObject.transform.position = position;
        s.source = soundGameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;
        s.source.loop = s.loop;

        if (s.spatial)
        {
            s.source.rolloffMode = AudioRolloffMode.Linear;
            s.source.spatialBlend = 1;
            s.source.minDistance = s.minDistance;
            s.source.maxDistance = s.maxDistance;
            s.source.dopplerLevel = 0;
            s.source.spread = s.spread;
        }

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();

        Destroy(soundGameObject, duration);
    }

    public void PlaySoundForMe(string audioName, Vector3 position, float duration)
    {
        Sound s = FindSoundByName(audioName);

        GameObject soundGameObject = new GameObject("Sound");
        soundGameObject.transform.position = position;
        s.source = soundGameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;
        s.source.loop = s.loop;

        if (s.spatial)
        {
            s.source.rolloffMode = AudioRolloffMode.Linear;
            s.source.spatialBlend = 1;
            s.source.minDistance = s.minDistance;
            s.source.maxDistance = s.maxDistance;
            s.source.dopplerLevel = 0;
            s.source.spread = s.spread;
        }

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();

        Destroy(soundGameObject, duration);
    }

    public void PlaySound(string audioName, GameObject gameObject)
    {
        Sound s = FindSoundByName(audioName);

        s.source = gameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;
        s.source.loop = s.loop;

        if (s.spatial)
        {
            s.source.rolloffMode = AudioRolloffMode.Linear;
            s.source.spatialBlend = 1;
            s.source.minDistance = s.minDistance;
            s.source.maxDistance = s.maxDistance;
            s.source.dopplerLevel = 0;
            s.source.spread = s.spread;
        }

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();
    }

    public void PlaySound(int audioIndex, GameObject gameObject)
    {
        Sound s = sounds[audioIndex];

        s.source = gameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = s.volume * (masterVolume / 100.0f);
        s.source.pitch = s.pitch;
        s.source.loop = s.loop;

        if (s.spatial)
        {
            s.source.rolloffMode = AudioRolloffMode.Linear;
            s.source.spatialBlend = 1;
            s.source.minDistance = s.minDistance;
            s.source.maxDistance = s.maxDistance;
            s.source.dopplerLevel = 0;
            s.source.spread = s.spread;
        }

        if (!soundsOn)
            s.source.mute = true;
        s.source.Play();
    }

    public void PlaySound(int audioIndex, GameObject gameObject, bool loop, bool spatial, bool randomizePitch, float volume, float pitch, float minDistance, float maxDistance, float mode, float pitchRange)
    {
        Sound s = sounds[audioIndex];

        s.source = gameObject.AddComponent<AudioSource>();
        s.source.clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
        s.source.volume = volume;

        if(randomizePitch)
            s.source.pitch = UnityEngine.Random.Range(pitch - pitchRange, pitch + pitchRange);
        else
            s.source.pitch = pitch;

        s.source.loop = loop;

        if (spatial)
        {
            if (mode == 0)
                s.source.rolloffMode = AudioRolloffMode.Linear;
            else
                s.source.rolloffMode = AudioRolloffMode.Logarithmic;
            s.source.spatialBlend = 1;
            s.source.minDistance = minDistance;
            s.source.maxDistance = maxDistance;
            s.source.dopplerLevel = 0;
            s.source.spread = s.spread;
        }

        s.source.Play();
    }


    // *** MUSIC ***

    public void Play(string name)
    {
        Sound s = FindThemeByName(name);
        if(s == null)
        {
            Debug.Log("Sound: " + name + " not found!");
            return;
        }

        s.source.volume = 0;
        s.source.Play();
        StartCoroutine(StartFade(s.source, 1.25f, SettingsManager.Instance.audioSettingsData.musicVolume * (SettingsManager.Instance.audioSettingsData.masterVolume / 100.0f)));
    }

    public void PlayWithoutFading(string name)
    {
        Sound s = FindThemeByName(name);
        if (s == null)
        {
            Debug.Log("Sound: " + name + " not found!");
            return;
        }

        s.source.volume = SettingsManager.Instance.audioSettingsData.musicVolume * (SettingsManager.Instance.audioSettingsData.masterVolume / 100.0f);
        s.source.time = 0;
        s.source.Play();
    }

    public void StopMenuTheme(string name)
    {
        menuTheme = FindThemeByName(name).source;

        float currentTimePos = menuTheme.time;
        int factor = Mathf.FloorToInt(currentTimePos / 4.8f) + 1;
        stopMenuThemePosition = 4.8f * factor;

        switchedScene = true;
    }

    public void Stop(string name)
    {
        Sound s = FindThemeByName(name);
        if (s == null)
        {
            Debug.Log("Sound: " + name + " not found!");
            return;
        }

        StartCoroutine(StartFadeAndStop(s.source, 0.75f, 0));
    }

    

    // ****** SETTINGS METHODS ******

    public void AdjustMusicVolume()
    {
        foreach (Sound s in themes)
        {
            s.source.volume = musicVolume * (masterVolume / 100.0f);
        }

        //music.volume = musicVolume * (masterVolume / 100.0f);
    }

    public void OnChangeMusicVolume(float volume)
    {
        musicVolume = volume;

        foreach (Sound s in themes)
        {
            s.source.volume = musicVolume * (masterVolume / 100.0f);
        }

        //music.volume = musicVolume * (masterVolume / 100.0f);
    }

    public void OnChangeSoundEffectsVolume(float volume)
    {
        soundEffectVolume = volume;
        foreach (Sound s in sounds)
        {
            s.volume = volume;
        }
    }

    public void OnChangeInterfaceVolume(float volume)
    {
        interfaceSoundVolume = volume;
        foreach (Sound s in interfaceSounds)
        {
            s.volume = volume;
        }
    }

    public void OnToggleSound()
    {
        if (!soundsOn)
        {
            foreach (Sound s in themes)
            {
                s.source.mute = true;
            }
            //music.mute = true;
        }
        else
        {
            foreach (Sound s in themes)
            {
                s.source.mute = false;
            }
            //music.mute = false;
        }
    }

    public void SetAudioSettingsData(float masterVolume, float musicVolume, float soundEffectsVolume, float interfaceSoundsVolume, bool soundsOn)
    {
        this.masterVolume = masterVolume;
        OnChangeMusicVolume(musicVolume);
        OnChangeSoundEffectsVolume(soundEffectsVolume);
        OnChangeInterfaceVolume(interfaceSoundsVolume);
        this.soundsOn = soundsOn;
        OnToggleSound();
    }



    // ****** EVENT CALLBACK METHODS ******

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string currentName = scene.name;
        if (currentName == "Game")
        {
            soundsParent = GameObject.FindGameObjectWithTag("SoundsParent").transform;
            StopMenuTheme("Menu_Theme");
        }
    }

    private void OnSceneUnloaded(Scene scene)
    {
        string currentName = scene.name;
        if(currentName == "Game")
        {
            soundsParent = this.transform;
            StartCoroutine(ReturnToMenu());
        }
    }



    // ****** HELPER METHODS ******

    private IEnumerator ReturnToMenu()
    {
        Stop("Battle_Theme");
        yield return new WaitForSeconds(0.5f);
        Play("Menu_Theme");
    }

    private static IEnumerator StartFade(AudioSource audioSource, float duration, float targetVolume)
    {
        float currentTime = 0;
        float start = audioSource.volume;
        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(start, targetVolume, currentTime / duration);
            yield return null;
        }
        yield break;
    }
    private static IEnumerator StartFadeAndStop(AudioSource audioSource, float duration, float targetVolume)
    {
        float currentTime = 0;
        float start = audioSource.volume;
        while (currentTime < duration)
        {
            currentTime += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(start, targetVolume, currentTime / duration);
            yield return null;
        }
        audioSource.Stop();
        yield break;
    }

    private GameObject FindPlayer(uint playerID)
    {
        GameObject targetPlayer = null;
        GameObject[] bluePlayers = GameObject.FindGameObjectsWithTag("Player_Blue");
        GameObject[] redPlayers = GameObject.FindGameObjectsWithTag("Player_Red");
        foreach (GameObject player in bluePlayers)
        {
            if (player.GetComponent<NetworkIdentity>().netId == playerID)
                targetPlayer = player;
        }
        if (targetPlayer == null)
        {
            foreach (GameObject player in redPlayers)
            {
                if (player.GetComponent<NetworkIdentity>().netId == playerID)
                    targetPlayer = player;
            }
        }

        return targetPlayer;
    }

    private Sound FindThemeByName(string name)
    {
        return Array.Find(themes, sound => sound.name == name);
    }

    private Sound FindSoundByName(string name)
    {
        return Array.Find(sounds, sound => sound.name == name);
    }

    private Sound FindInterfaceSoundByName(string name)
    {
        return Array.Find(interfaceSounds, sound => sound.name == name);
    }
}
