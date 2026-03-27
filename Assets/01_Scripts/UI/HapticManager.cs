using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HapticManager : MonoBehaviour
{
    public static HapticManager Instance;

    public static float HAPTIC_INTERVAL = 0.15f;

    private float _lastHapticTime;

    public bool isActive = true;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }


    }

    public void SuccessHaptic()
    {
        if (isActive)
        {
            if ((Time.time - _lastHapticTime) > HAPTIC_INTERVAL)
            {
                _lastHapticTime = Time.time;
                Taptic.Success();
            }
        }
    }
    public void FailedHaptic()
    {
        if (isActive)
        {
            if ((Time.time - _lastHapticTime) > HAPTIC_INTERVAL)
            {
                _lastHapticTime = Time.time;
                Taptic.Failure();
            }
        }
    }
    public void LightHaptic()
    {
        if (isActive)
        {
            if ((Time.time - _lastHapticTime) > HAPTIC_INTERVAL)
            {
                _lastHapticTime = Time.time;
                Taptic.Light();
            }
        }
    }
    public void MediumHaptic()
    {
        if (isActive)
        {
            if ((Time.time - _lastHapticTime) > HAPTIC_INTERVAL)
            {
                _lastHapticTime = Time.time;
                Taptic.Medium();
            }
        }
    }
    public void HeavyHaptic()
    {
        if (isActive)
        {
            if ((Time.time - _lastHapticTime) > HAPTIC_INTERVAL)
            {
                _lastHapticTime = Time.time;
                Taptic.Heavy();
            }
        }

    }
    public void SetActive(bool state)
    {
        isActive = state;
        if (isActive)
        {
            PlayerPrefs.SetInt("Haptic", 1);
        }
        else
        {
            PlayerPrefs.SetInt("Haptic", 0);
        }
        
        if (isActive) MediumHaptic();

    }
    public void HapticToggle()
    {
        SetActive(!isActive);
    }
}
