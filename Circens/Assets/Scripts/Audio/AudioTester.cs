using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AudioTester : MonoBehaviour
{
    [Header("Scene References")]
    public AudioListener source;
    public AudioListener target;
    public GameObject soundObject;
    public AudioManager audioManager;
    public GameObject player;

    [Header("UI References")]
    public Text currentSoundText;
    public GameObject spatialSliders;
    public GameObject randomizePitch;
    [Header("Slider References")]
    public Slider volumeSlider;
    public Slider pitchSlider;
    public Slider minDistanceSlider;
    public Slider maxDistanceSlider;
    public Slider rollOffModeSlider;
    public Slider randomizePitchSlider;
    public Slider switchPlayerlider;
    [Header("Value References")]
    public Text volumeValue;
    public Text pitchValue;
    public Text minDistanceValue;
    public Text maxDistanceValue;
    public Text randomizePitchValue;
    [Header("Toggle References")]
    public Toggle loopToggle;
    public Toggle randomizePitchToggle;
    public Toggle spatialToggle;

    private int currentSoundIndex = 0;
    private float currentMinDistance;
    private float currentMaxDistance;


    public void OnVolumeChange(float value)
    {
        volumeValue.text = value.ToString("F2");
    }

    public void OnPitchChange(float value)
    {
        pitchValue.text = value.ToString("F2");
    }

    public void OnMinDistanceChange(float value)
    {
        minDistanceValue.text = value.ToString("F0");
        currentMinDistance = value;
    }

    public void OnMaxDistanceChange(float value)
    {
        maxDistanceValue.text = value.ToString("F0");
        currentMaxDistance = value;
    }

    public void OnRandomizePitchChange(float value)
    {
        randomizePitchValue.text = value.ToString("F2");
    }

    public void OnRandomizePitchToggleChange()
    {
        if (randomizePitchToggle.isOn)
            randomizePitch.SetActive(true);
        else
            randomizePitch.SetActive(false);
    }

    public void OnSpatialToggleChange()
    {
        if (spatialToggle.isOn)
            spatialSliders.SetActive(true);
        else
            spatialSliders.SetActive(false);
    }

    public void OnSwitchPlayersSliderChange()
    {
        if (switchPlayerlider.value == 0)
            player = target.gameObject.transform.root.gameObject;
        else
            player = source.gameObject.transform.root.gameObject;
    }

    public void Start()
    {
        Sound s = audioManager.sounds[currentSoundIndex];
        SetInitValues(s);
    }

    public void Update()
    {
        // Change Sounds
        if (Input.GetKeyDown(KeyCode.A))
        {
            currentSoundIndex--;

            if (currentSoundIndex < 0)
                currentSoundIndex = audioManager.sounds.Length - 1;

            currentSoundText.text = audioManager.sounds[currentSoundIndex].name;
            Sound s = audioManager.sounds[currentSoundIndex];
            SetInitValues(s);
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            audioManager.PlaySound(currentSoundIndex, soundObject, loopToggle.isOn, spatialToggle.isOn, randomizePitchToggle.isOn, volumeSlider.value, pitchSlider.value, minDistanceSlider.value, maxDistanceSlider.value, rollOffModeSlider.value, randomizePitchSlider.value);
        }
        else if (Input.GetKeyDown(KeyCode.D))
        {
            currentSoundIndex++;

            if (currentSoundIndex > audioManager.sounds.Length - 1)
                currentSoundIndex = 0;

            currentSoundText.text = audioManager.sounds[currentSoundIndex].name;
            Sound s = audioManager.sounds[currentSoundIndex];
            SetInitValues(s);
        }
        
        // Move Target
        if (Input.GetKey(KeyCode.RightArrow))
        {
            player.transform.position += new Vector3(.1f, 0, 0);
        }
        else if (Input.GetKey(KeyCode.LeftArrow))
        {
            player.transform.position += new Vector3(-.1f, 0, 0);
        }
        else if (Input.GetKey(KeyCode.UpArrow))
        {
            player.transform.position += new Vector3(0, 0, .1f);
        }
        else if (Input.GetKey(KeyCode.DownArrow))
        {
            player.transform.position += new Vector3(0, 0, -.1f);
        }
        else if (Input.GetKey(KeyCode.Space))
        {
            player.transform.Rotate(new Vector3(0, 0.25f, 0));
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(soundObject.transform.position, currentMinDistance);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(soundObject.transform.position, currentMaxDistance);
    }

    private void SetInitValues(Sound s)
    {
        volumeSlider.value = s.volume;
        volumeValue.text = s.volume.ToString("F2");

        pitchSlider.value = s.pitch;
        pitchValue.text = s.pitch.ToString("F2");

        if (randomizePitchToggle.isOn)
            randomizePitch.SetActive(true);
        else
            randomizePitch.SetActive(false);

        if (s.spatial)
        {
            spatialToggle.isOn = true;
            spatialSliders.SetActive(true);

            minDistanceSlider.value = s.minDistance;
            minDistanceValue.text = s.minDistance.ToString("F0");
            currentMinDistance = s.minDistance;

            maxDistanceSlider.value = s.maxDistance;
            maxDistanceValue.text = s.maxDistance.ToString("F0");
            currentMaxDistance = s.maxDistance;

            if (rollOffModeSlider.value == 0)
                rollOffModeSlider.value = 0;
            else
                rollOffModeSlider.value = 1;
        }
        else
        {
            spatialToggle.isOn = false;
            spatialSliders.SetActive(false);
        }

        if (s.loop)
            loopToggle.isOn = true;
        else
            loopToggle.isOn = false;   
    }
}
