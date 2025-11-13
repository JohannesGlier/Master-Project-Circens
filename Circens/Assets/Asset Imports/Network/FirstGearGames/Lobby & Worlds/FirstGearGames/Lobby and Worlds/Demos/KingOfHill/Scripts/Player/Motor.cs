using Mirror;
using UnityEngine;


namespace FirstGearGames.LobbyAndWorld.Demos.KingOfTheHill
{

    public class Motor : NetworkBehaviour
    {

        /// <summary>
        /// How quickly to accelerate.
        /// </summary>
        [Tooltip("How quickly to accelerate.")]
        [SerializeField]
        private float _acceleration = 10f;

        /// <summary>
        /// Rigidbody on this object.
        /// </summary>
        private Rigidbody _rigidbody;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (!base.hasAuthority)
                return;

            Vector2 input = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")
                );

            if (input != Vector2.zero)
            {
                Move(input);
                //If only client also send to server.
                if (!NetworkServer.active)
                    CmdMove(input);
            }
        }

        [Command(channel = 1)]
        private void CmdMove(Vector2 input)
        {
            Move(input);
        }

        private void Move(Vector2 input)
        {
            _rigidbody.AddForce(new Vector3(input.x, 0f, input.y) * _acceleration);
        }
    }


}