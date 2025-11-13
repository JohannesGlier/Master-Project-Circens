using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;

public static class SaveSystem
{
    // ***** AUDIO ******

    public static void SaveAudioSettings(List<AudioSettingsData> audioSettingsData)
    {
        BinaryFormatter formatter = new BinaryFormatter();
        string path = Application.persistentDataPath + "/audioSettings";
        FileStream stream = new FileStream(path, FileMode.Create);

        string audioSettingsJson = JsonHelper.ToJson<AudioSettingsData>(audioSettingsData.ToArray());

        formatter.Serialize(stream, audioSettingsJson);
        stream.Close();
    }

    public static List<AudioSettingsData> LoadAudioSettings()
    {
        string path = Application.persistentDataPath + "/audioSettings";
        if (File.Exists(path))
        {
            BinaryFormatter formatter = new BinaryFormatter();
            FileStream stream = new FileStream(path, FileMode.Open);

            string audioSettingsJson = formatter.Deserialize(stream) as string;
            stream.Close();

            List<AudioSettingsData> audioSettings = JsonHelper.FromJson<AudioSettingsData>(audioSettingsJson).ToList();
            return audioSettings;
        }
        else
        {
            Debug.LogWarning("Audio Settings Save file not found in " + path);
            return null;
        }
    }



    // ***** GRAPHICS ******

    public static void SaveGraphicsSettings(List<GraphicsSettingsData> graphicsSettingsData)
    {
        BinaryFormatter formatter = new BinaryFormatter();
        string path = Application.persistentDataPath + "/graphicsSettings";
        FileStream stream = new FileStream(path, FileMode.Create);

        string graphicsSettingsJson = JsonHelper.ToJson<GraphicsSettingsData>(graphicsSettingsData.ToArray());

        formatter.Serialize(stream, graphicsSettingsJson);
        stream.Close();
    }

    public static List<GraphicsSettingsData> LoadGraphicsSettings()
    {
        string path = Application.persistentDataPath + "/graphicsSettings";
        if (File.Exists(path))
        {
            BinaryFormatter formatter = new BinaryFormatter();
            FileStream stream = new FileStream(path, FileMode.Open);

            string graphicsSettingsJson = formatter.Deserialize(stream) as string;
            stream.Close();

            List<GraphicsSettingsData> graphicsSettings = JsonHelper.FromJson<GraphicsSettingsData>(graphicsSettingsJson).ToList();
            return graphicsSettings;
        }
        else
        {
            Debug.LogWarning("Graphics Settings Save file not found in" + path);
            return null;
        }
    }



    // ***** CONTROLS ******

    public static void SaveControlsSettings(List<ControlsSettingsData> controlsSettingsData)
    {
        BinaryFormatter formatter = new BinaryFormatter();
        string path = Application.persistentDataPath + "/controlsSettings";
        FileStream stream = new FileStream(path, FileMode.Create);

        string controlsSettingsJson = JsonHelper.ToJson<ControlsSettingsData>(controlsSettingsData.ToArray());

        formatter.Serialize(stream, controlsSettingsJson);
        stream.Close();
    }

    public static List<ControlsSettingsData> LoadControlsSettings()
    {
        string path = Application.persistentDataPath + "/controlsSettings";
        if (File.Exists(path))
        {
            BinaryFormatter formatter = new BinaryFormatter();
            FileStream stream = new FileStream(path, FileMode.Open);

            string controlsSettingsJson = formatter.Deserialize(stream) as string;
            stream.Close();

            List<ControlsSettingsData> controlsSettings = JsonHelper.FromJson<ControlsSettingsData>(controlsSettingsJson).ToList();
            return controlsSettings;
        }
        else
        {
            Debug.LogWarning("Controls Settings Save file not found in" + path);
            return null;
        }
    }



    // ***** CAMERA ******

    public static void SaveCameraSettings(List<CameraSettingsData> cameraSettingsData)
    {
        BinaryFormatter formatter = new BinaryFormatter();
        string path = Application.persistentDataPath + "/cameraSettings";
        FileStream stream = new FileStream(path, FileMode.Create);

        string cameraSettingsJson = JsonHelper.ToJson<CameraSettingsData>(cameraSettingsData.ToArray());

        formatter.Serialize(stream, cameraSettingsJson);
        stream.Close();
    }

    public static List<CameraSettingsData> LoadCameraSettings()
    {
        string path = Application.persistentDataPath + "/cameraSettings";
        if (File.Exists(path))
        {
            BinaryFormatter formatter = new BinaryFormatter();
            FileStream stream = new FileStream(path, FileMode.Open);

            string cameraSettingsJson = formatter.Deserialize(stream) as string;
            stream.Close();

            List<CameraSettingsData> cameraSettings = JsonHelper.FromJson<CameraSettingsData>(cameraSettingsJson).ToList();
            return cameraSettings;
        }
        else
        {
            Debug.LogWarning("Camera Settings Save file not found in" + path);
            return null;
        }
    }
}

public static class JsonHelper
{
    public static T[] FromJson<T>(string json)
    {
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
        return wrapper.Items;
    }

    public static string ToJson<T>(T[] array)
    {
        Wrapper<T> wrapper = new Wrapper<T>();
        wrapper.Items = array;
        return JsonUtility.ToJson(wrapper);
    }

    public static string ToJson<T>(T[] array, bool prettyPrint)
    {
        Wrapper<T> wrapper = new Wrapper<T>();
        wrapper.Items = array;
        return JsonUtility.ToJson(wrapper, prettyPrint);
    }

    [Serializable]
    private class Wrapper<T>
    {
        public T[] Items;
    }
}
