using Mirror;
using System;
using UnityEngine;

namespace FirstGearGames.Mirrors.Assets.ColliderRollbacks
{

    public class RollbackManager : MonoBehaviour
    {

        #region Types.
        public enum PhysicsTypes
        {
            TwoDimensional = 1,
            ThreeDimensional = 2,
            Both = 4
        }
        #endregion

        #region Public.
        /// <summary>
        /// Dispatched when a snapshot should be created.
        /// </summary>
        public static event Action OnCreateSnapshot;
        /// <summary>
        /// Dispatched when colliders should return forward.
        /// </summary>
        public static event Action OnReturnForward;
        /// <summary>
        /// Dispatched when a rollback should occur.
        /// </summary>
        public static event Action<float> OnRollback;
        #endregion

        #region Private.
        /// <summary>
        /// Physics used when rolling back.
        /// </summary>
        private static PhysicsTypes _rollbackPhysics;
        #endregion

        #region Const.
        /// <summary>
        /// Maximum amount of time colliders can roll back.
        /// </summary>
        public const float MAX_ROLLBACK_TIME = 1f;
        #endregion

        private void FixedUpdate()
        {
            if (NetworkServer.active)
                OnCreateSnapshot?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void FirstInitialize()
        {
            GameObject go = new GameObject();
            go.name = "RollbackManager";
            go.AddComponent<RollbackManager>();
            DontDestroyOnLoad(go);
        }

        /// <summary>
        /// Returns all ColliderRollback objects back to their original position.
        /// </summary>
        public static void ReturnForward()
        {
            OnReturnForward?.Invoke();
            SyncTransforms(_rollbackPhysics);
        }

        /// <summary>
        /// Rolls back colliders based on a fixed frame.
        /// </summary>
        /// <param name="fixedFrame"></param>
        /// <param name="physicsType"></param>
        public static void RollbackSteps(float fixedFrame, PhysicsTypes physicsType)
        {   
            //Difference between current frame and requested frame.
            float frameDiff = FixedTimeSync.FixedFrame - fixedFrame;
            //Time difference between current frame and requested frame.
            float timeDiff;

            //Frame diff is negative. Shouldn't be possible.
            if (frameDiff <= 0)
                timeDiff = 0f;
            else
                timeDiff = Time.fixedDeltaTime * frameDiff;

            if (timeDiff != 0f)
                RollbackTime(timeDiff, physicsType);
        }

        /// <summary>
        /// Rolls back colliders based on time.
        /// </summary>
        /// <param name="data">Data used in the rollback.</param>
        /// <param name="physicsType">Type of cast you plan on using. EG: if your cast during this rollback are only going to be Physic2D, choose PhysicsTypes.TwoDimensional.</param>
        private static void RollbackTime(float rollbackTime, PhysicsTypes physicsType)
        {
            OnRollback?.Invoke(rollbackTime);

            _rollbackPhysics = physicsType;
            SyncTransforms(physicsType);
        }


        /// <summary>
        /// Applies transforms for the specified physics type.
        /// </summary>
        /// <param name="physicsType"></param>
        private static void SyncTransforms(PhysicsTypes physicsType)
        {
            if (physicsType == PhysicsTypes.ThreeDimensional)
            {
                Physics.SyncTransforms();
            }
            else if (physicsType == PhysicsTypes.TwoDimensional)
            {
                Physics2D.SyncTransforms();
            }
            else
            {
                Physics.SyncTransforms();
                Physics2D.SyncTransforms();
            }
        }
    }

}