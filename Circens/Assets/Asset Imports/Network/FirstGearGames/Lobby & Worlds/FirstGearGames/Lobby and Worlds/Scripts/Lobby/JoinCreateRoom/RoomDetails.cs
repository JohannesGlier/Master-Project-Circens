
using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace FirstGearGames.LobbyAndWorld.Lobbies.JoinCreateRoomCanvases
{
    public class RoomDetails
    {
        public RoomDetails() { }
        public RoomDetails(string name,string password, bool lockOnStart, int maxPlayers)
        {
            Name = name;
            Password = password;
            IsPassworded = !string.IsNullOrEmpty(password);
            LockOnStart = lockOnStart;
            MaxPlayers = maxPlayers;
            CreationTime = DateTime.Now.Ticks;
        }

        /// <summary>
        /// Name of this room.
        /// </summary>
        public string Name;
        /// <summary>
        /// Maximum players which may join this room.
        /// </summary>
        public int MaxPlayers;
        /// <summary>
        /// True if this room has started.
        /// </summary>
        public bool IsStarted;
        /// <summary>
        /// True if this room requires a password.
        /// </summary>
        public bool IsPassworded;
        /// <summary>
        /// Time when the room was created.
        /// </summary>
        public long CreationTime;
        /// <summary>
        /// Password for this room. This will only exist on the server.
        /// </summary>
        [System.NonSerialized]
        public string Password = string.Empty;
        /// <summary>
        /// True to lock the room from new joiners after the game starts.
        /// </summary>
        public bool LockOnStart;
        /// <summary>
        /// Scenes loaded for this room. Only available on server.
        /// </summary>
        [System.NonSerialized]
        public HashSet<Scene> Scenes = new HashSet<Scene>();
        /// <summary>
        /// Members in this room. Using an array so that it can serialize over Mirror.
        /// </summary>
        public List<NetworkIdentity> MemberIds = new List<NetworkIdentity>();
        /// <summary>
        /// Members which have started the game, and are currently in the game scene.
        /// </summary>
        // [System.NonSerialized]
        public List<NetworkIdentity> StartedMembers = new List<NetworkIdentity>();
        /// <summary>
        /// Members kicked from this room. Only stored on the server.
        /// </summary>
        [System.NonSerialized]
        public List<NetworkIdentity> KickedIds = new List<NetworkIdentity>();

        /// <summary>
        /// Adds to Members.
        /// </summary>
        /// <param name="clientId"></param>
        internal void AddMember(NetworkIdentity clientId)
        {            
            if (!MemberIds.Contains(clientId))
                MemberIds.Add(clientId);

            if (MemberIds.Count == MaxPlayers)
            {
                UnityEngine.Debug.Log("Raum ist voll - Update Creation Time");
                CreationTime = DateTime.Now.Ticks;
            }
        }

        /// <summary>
        /// Adds a member to StartedMembers.
        /// </summary>
        /// <param name="clientId"></param>
        internal void AddStartedMember(NetworkIdentity clientId)
        {
            if (!StartedMembers.Contains(clientId))
                StartedMembers.Add(clientId);
        }
        /// <summary>
        /// Removes from Members.
        /// </summary>
        /// <param name="clientId"></param>
        internal bool RemoveMember(NetworkIdentity clientId)
        {
            int index = MemberIds.IndexOf(clientId);
            if (index != -1)
            {
                MemberIds.RemoveAt(index);
                //Also try to remove from started.
                StartedMembers.Remove(clientId);
                return true;
            }
            else
            {
                return false;
            }
        }
        /// <summary>
        /// Clears MemberIds.
        /// </summary>
        internal void ClearMembers()
        {
            MemberIds.Clear();
        }

        /// <summary>
        /// Returns if a client is kicked from this room.
        /// </summary>
        /// <param name="clientId"></param>
        /// <returns></returns>
        internal bool IsKickedMember(NetworkIdentity clientId)
        {
            return KickedIds.Contains(clientId);
        }

        /// <summary>
        /// Adds to kicked.
        /// </summary>
        /// <param name="clientId"></param>
        internal void AddKicked(NetworkIdentity clientId)
        {
            //Already in kicked.
            if (IsKickedMember(clientId))
                return;

            KickedIds.Add(clientId);
        }
    }
}