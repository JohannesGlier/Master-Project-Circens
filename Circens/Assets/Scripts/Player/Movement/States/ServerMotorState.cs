using UnityEngine;

namespace FirstGearGames.AuthoritativeMovement.Motors.MiletonePlatforms
{

    /// <summary>
    /// State of the motor sent from the server.
    /// </summary>
    public struct ServerMotorState
    {
        public uint FixedFrame;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Velocity;
        public Vector3 AngularVelocity;
        public Vector3 GrapplePoint;
        public uint PlayerID;
        public float Spring;
        public float Damp;
        public float MassScale;
        public sbyte TimingStepChange;
    }
}