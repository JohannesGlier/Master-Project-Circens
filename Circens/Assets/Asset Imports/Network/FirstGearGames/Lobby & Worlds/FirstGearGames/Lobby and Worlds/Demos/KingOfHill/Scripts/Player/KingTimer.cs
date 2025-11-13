using Mirror;
using System;
using TMPro;
using UnityEngine;

public class KingTimer : NetworkBehaviour
{
    /// <summary>
    /// Called when timer hits 0.
    /// </summary>
    public event Action<NetworkIdentity> OnTimerComplete;
    /// <summary>
    /// Text to show time remaining.
    /// </summary>
    [Tooltip("Text to show time remaining.")]
    [SerializeField]
    private TextMeshProUGUI _timeText;
    /// <summary>
    /// Transform to rotate towards camera.
    /// </summary>
    [Tooltip("Transform to rotate towards camera.")]
    [SerializeField]
    private Transform _facingTransform;
    /// <summary>
    /// How high to be above the player.
    /// </summary>
    [Tooltip("How high to be above the player.")]
    [SerializeField]
    private float _offset = 0.65f;

    /// <summary>
    /// Time left to become king of the plane.
    /// </summary>
    [SyncVar(hook = nameof(On_TimeLeft))]
    private float _timeLeft = 50f;

    /// <summary>
    /// True if timer is running.
    /// </summary>
    private bool _running = true;

    private void Update()
    {
        if (base.isClient)
        {
            Camera c = Camera.main;
            if (c != null)
            {
                _facingTransform.position = transform.position + new Vector3(0f, _offset, 0f);
                _facingTransform.LookAt(transform.position + c.transform.rotation * Vector3.forward, c.transform.rotation * Vector3.up);
            }
        }
        if (base.isServer)
        {
            if (_running)
            {
                _timeLeft = Mathf.Clamp(_timeLeft - Time.deltaTime, 0f, _timeLeft);
                if (_timeLeft <= 0f)
                    TimerComplete();
            }
        }
    }

    /// <summary>
    /// Stops the timer.
    /// </summary>
    public void StopTimer()
    {
        _running = false;
    }
    /// <summary>
    /// Stops the timer.
    /// </summary>
    private void TimerComplete()
    {
        StopTimer();
        OnTimerComplete?.Invoke(base.netIdentity);
    }

    /// <summary>
    /// Called when server updates Timeleft.
    /// </summary>
    /// <param name="prev"></param>
    /// <param name="next"></param>
    private void On_TimeLeft(float prev, float next)
    {
        int result = Mathf.RoundToInt(next);
        _timeText.text = result.ToString();
    }
}
