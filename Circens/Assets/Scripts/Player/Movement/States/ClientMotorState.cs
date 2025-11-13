using UnityEngine;

namespace FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms
{

    /// <summary>
    /// State of the motor sent from the client.
    /// </summary>
    public struct ClientMotorState
    {
        public uint FixedFrame;
        public float Horizontal;
        public float Forward;
        public bool Hook;
        public Vector3 GrapplePoint;
        public uint PlayerID;
        public uint HookingPlayerID;
        public float Spring;
        public float Damp;
        public float MassScale;
        public byte ActionCodes;
    }
}