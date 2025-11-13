using FirstGearGames.LobbyAndWorld.Clients;
using FirstGearGames.LobbyAndWorld.Global;
using FirstGearGames.LobbyAndWorld.Global.Canvases;
using FirstGearGames.Utilities.Objects;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases
{


    public class CreateRoomMenu : MonoBehaviour
    {
        #region Serialized.
        /// <summary>
        /// Button to create a room.
        /// </summary>
        [Tooltip("Button to create a room.")]
        [SerializeField]
        private Button _createRoomButton;

        [SerializeField]
        private CanvasGroup _settingsButtoncanvasGroup;
        /// <summary>
        /// Text holding the room name.
        /// </summary>
        [Tooltip("Text holding the room name.")]
        [SerializeField]
        private TMP_InputField _nameText;
        /// <summary>
        /// Text holding the room password.
        /// </summary>
        [Tooltip("Text holding the room password.")]
        [SerializeField]
        private TMP_InputField _passwordText;
        /// <summary>
        /// Lock On Start toggle.
        /// </summary>
        [Tooltip("Lock On Start toggle.")]
        [SerializeField]
        private Toggle _lockOnStart;
        /// <summary>
        /// Dropdown holding player count.
        /// </summary>
        [Tooltip("Dropdown holding player count.")]
        [SerializeField]
        private TMP_Dropdown _playerCount;
        /// <summary>
        /// Object that spawns when selecting a champion.
        /// </summary>
        [Tooltip("Object that spawns when selecting a champion.")]
        [SerializeField]
        private GameObject[] championMenuPrefabs;
        [SerializeField]
        private GameObject[] championSelectionImage;
        [SerializeField]
        private GameObject[] championDescriptions;
        /// <summary>
        /// Spawnpoint for the championMenuPrefab.
        /// </summary>
        [Tooltip("Spawnpoint for the championMenuPrefab.")]
        [SerializeField]
        private Transform championSpawnPoint;

        [SerializeField]
        private TMP_Text errorMessage;
       


        #endregion

        #region Private.
        /// <summary>
        /// CanvasGroup on this object.
        /// </summary>
        private CanvasGroup _canvasGroup;
        /// <summary>
        /// True if awaiting a create response from the server.
        /// </summary>
        private bool _awaitingCreateResponse = false;
        /// <summary>
        /// Determines which champion is currently selected.
        /// </summary>
        private int selectedChampionID = 0;
        /// <summary>
        /// Reference to the currently selected champion.
        /// </summary>
        private GameObject selectedChampion;
        /// <summary>
        /// Determines if bot is selected or not.
        /// </summary>
        private bool botActivated = false;
        #endregion

        /// <summary>
        /// Initialize this script for use. Should only be completed once.
        /// </summary>
        /// <param name="joinCreateRoomCanvas"></param>
        public void FirstInitialize()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            //Rebuild player count.
            _playerCount.ClearOptions();
            List<string> options = new List<string>();
            int minimum = LobbyNetwork.ReturnMinimumPlayers();
            int maximum = LobbyNetwork.ReturnMaximumPlayers();
            for (int i = minimum; i < maximum; i++)
                options.Add(i.ToString());

            _playerCount.AddOptions(options);
            selectedChampion = Instantiate(championMenuPrefabs[0], championSpawnPoint) as GameObject;
            championDescriptions[0].SetActive(true);

            Reset();
        }

        /// <summary>
        /// Resets canvases as though first login.
        /// </summary>
        public void Reset()
        {
            _awaitingCreateResponse = false;
            ShowRoomCreatedFailed();
        }

        /// <summary>
        /// Called when create room is clicked.
        /// </summary>
        public void OnClick_CreateRoom()
        {
            if (_awaitingCreateResponse)
                return;

            string roomName = _nameText.text.Trim();
            string password = _passwordText.text;
            int playerCount = 16; //ConvertPlayerCount(_playerCount.captionText.text);

            string failedReason = string.Empty;
            //If cannot create,
            if (!LobbyNetwork.SanitizeRoomName(ref roomName, ref failedReason) || !LobbyNetwork.SanitizePlayerCount(playerCount, ref failedReason))
            {
                StartCoroutine(ShowErrorMessage(3.0f, failedReason));
                //GlobalManager.CanvasesManager.MessagesCanvas.InfoMessages.ShowTimedMessage(failedReason, MessagesCanvas.BRIGHT_ORANGE);
            }
            //Can try to create.
            else
            {
                _awaitingCreateResponse = true;
                LobbyNetwork.SanitizeTextMeshProString(ref password);                
                LobbyNetwork.CreateRoom(roomName, password, false, playerCount);
                //LobbyNetwork.CreateRoom(roomName, password, _lockOnStart.isOn, playerCount);
            }
        }     

        private IEnumerator ShowErrorMessage(float duration, string errorText)
        {
            errorMessage.text = errorText;
            yield return new WaitForSeconds(duration);
            errorMessage.text = "";
        }

        public void OnClick_NextChampion()
        {
            Destroy(selectedChampion.gameObject);

            championSelectionImage[selectedChampionID].GetComponent<Image>().color = new Color32(255, 255, 255, 1);
            championDescriptions[selectedChampionID].SetActive(false);
            selectedChampionID++;
            
            if (selectedChampionID > championMenuPrefabs.Length - 1)
                selectedChampionID = 0;

            championSelectionImage[selectedChampionID].GetComponent<Image>().color = new Color32(255, 126, 0, 215);

            ClientInstance.Instance.SetSelectedChampionID(selectedChampionID);
            selectedChampion = Instantiate(championMenuPrefabs[selectedChampionID], championSpawnPoint);
            championDescriptions[selectedChampionID].SetActive(true);
        }

        public void OnClick_SelectChampion(int index)
        {
            Destroy(selectedChampion.gameObject);

            foreach (GameObject ob in championSelectionImage)
                ob.GetComponent<Image>().color = new Color32(255, 255, 255, 1);

            foreach (GameObject ob in championDescriptions)
                ob.SetActive(false);

            selectedChampionID = index;
            
            championSelectionImage[selectedChampionID].GetComponent<Image>().color = new Color32(255, 126, 0, 215);

            ClientInstance.Instance.SetSelectedChampionID(selectedChampionID);
            selectedChampion = Instantiate(championMenuPrefabs[selectedChampionID], championSpawnPoint);
            championDescriptions[selectedChampionID].SetActive(true);
        }

        public void OnClick_PreviousChampion()
        {
            Destroy(selectedChampion.gameObject);

            championSelectionImage[selectedChampionID].GetComponent<Image>().color = new Color32(255, 255, 255, 1);
            championDescriptions[selectedChampionID].SetActive(false);
            selectedChampionID--;
            
            if (selectedChampionID < 0)
                selectedChampionID = championMenuPrefabs.Length - 1;

            championSelectionImage[selectedChampionID].GetComponent<Image>().color = new Color32(255, 126, 0, 215);

            ClientInstance.Instance.SetSelectedChampionID(selectedChampionID);
            selectedChampion = Instantiate(championMenuPrefabs[selectedChampionID], championSpawnPoint);
            championDescriptions[selectedChampionID].SetActive(true);
        }

        /// <summary>
        /// Sanitizes player count string.
        /// </summary>
        /// <param name="count"></param>
        /// <returns></returns>        
        private int ConvertPlayerCount(string countText)
        {
            int result;
            if (!int.TryParse(countText, out result))
                return 0;
            else
                return result;
        }


        /// <summary>
        /// Shows canvases for a successful room creation.
        /// </summary>
        public void ShowRoomCreatedSuccess()
        {
            _passwordText.text = string.Empty;
            _awaitingCreateResponse = false;
            _canvasGroup.SetActive(false, true);
            _settingsButtoncanvasGroup.SetActive(false, true);
        }
        /// <summary>
        /// Shows canvases for a failed room creation.
        /// </summary>
        public void ShowRoomCreatedFailed()
        {
            _awaitingCreateResponse = false;
            _canvasGroup.SetActive(true, true);
            _settingsButtoncanvasGroup.SetActive(true, true);
        }


        /// <summary>
        /// Called when successfully joined a room.
        /// </summary>
        public void ShowRoomJoinedSuccess()
        {
            _canvasGroup.SetActive(false, true);
            _settingsButtoncanvasGroup.SetActive(false, true);
        }
        /// <summary>
        /// Called when failed to joined a room.
        /// </summary>
        public void ShowRoomJoinedFailed()
        {
            _canvasGroup.SetActive(true, true);
            _settingsButtoncanvasGroup.SetActive(true, true);
        }

        /// <summary>
        /// Called when successfully leaving a room.
        /// </summary>
        public void ShowRoomLeftSuccess()
        {
            _canvasGroup.SetActive(true, true);
            _settingsButtoncanvasGroup.SetActive(true, true);
        }
        /// <summary>
        /// Called when failing to leave a room.
        /// </summary>
        public void ShowRoomLeftFailed()
        {
            _canvasGroup.SetActive(false, true);
            _settingsButtoncanvasGroup.SetActive(false, true);
        }
    }


}