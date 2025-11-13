using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;

public class MenuManager : NetworkBehaviour
{
    public static event Action OnShowMenu;
    public static event Action OnHideMenu;

    private bool active = false;

    private void Update()
    {
        if (hasAuthority)
        {
            if (Input.GetKeyDown((KeyCode)System.Enum.Parse(typeof(KeyCode), SettingsManager.Instance.controlsSettingsData.menu, true)))
            {
                if (!active)
                {
                    OnShowMenu.Invoke();
                    active = true;
                }
                else
                {
                    OnHideMenu.Invoke();
                    active = false;
                }
            }
        }
    }
}
