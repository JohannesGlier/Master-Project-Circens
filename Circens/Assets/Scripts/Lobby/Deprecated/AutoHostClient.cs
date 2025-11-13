using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using FirstGearGames.FlexSceneManager.LoadUnloadDatas;
using FirstGearGames.FlexSceneManager;

public class AutoHostClient : MonoBehaviour
{
    [SerializeField]
    private NetworkManager networkManager;

    private void Start()
    {
        if (!Application.isBatchMode)   // Headless build
        {
            Debug.Log($"=== Client Build ===");
            networkManager.StartClient();         
        }
        else
        {
            Debug.Log($"=== Server Build ===");
            OnClick_ChangeToServerScene();
        }
    }

    public void JoinLocal()
    {
        networkManager.networkAddress = "localhost";
        networkManager.StartClient();
    }

    [ServerCallback]
    public void OnClick_ChangeToServerScene()
    {
        SingleSceneData ssd = new SingleSceneData("Lobby");    // Hier setze ich auch das Handle
        FlexSceneManager.LoadNetworkedScenes(ssd, null);
    }
}
