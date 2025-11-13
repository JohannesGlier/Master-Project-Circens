using Mirror;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FirstGearGames.Mirrors.Assets.ColliderRollbacks
{


    public class FixedTimeSync : NetworkBehaviour
    {
 
        #region Serialized.
        /// <summary>
        /// How frequently to synchronize FixedFrame with clients. Lower values will often result in more accurate results for unstable pings. Slow paced games can use 15. Fast Paced games should use 4. Anything below 3 is likely placebo.
        /// </summary>
        [Tooltip("How frequently to synchronize FixedFrame with clients. Lower values will often result in more accurate results for unstable pings. Slow paced games can use 15. Fast Paced games should use 4. Anything below 3 is likely placebo.")]
        [Range(1f, 15f)]
        [SerializeField]
        private float _synchronizeInterval = 4f;
        /// <summary>
        /// 
        /// </summary>
        [Tooltip("How many ticks to subtract from InterpolatedFixedFrame. Can be used to fine tune rollback for interpolated objects. Generally fast paced games that update in FixedUpdate can use a value of 1. Other games may not need change, and can use 0.")]
        [Range(0, 20)]
        [SerializeField]
        private float _interpolationReduction = 2.25f;
        /// <summary>
        /// How many ticks to subtract from InterpolatedFixedFrame. Can be used to fine tune rollback for interpolated objects. Generally fast paced games that update in FixedUpdate can use a value of 1. Other games may not need change, and can use 0.
        /// </summary>
        public static float InterpolationReduction { get { return _instance._interpolationReduction; } }
        #endregion

        #region Private.
        /// <summary>
        /// 
        /// </summary>
        [SyncVar]
        private uint _fixedFrame;
        /// <summary>
        /// Current FixedFrame.
        /// </summary>
        public static uint FixedFrame
        {
            get { return _instance._fixedFrame; }
            private set { _instance._fixedFrame = value; }
        }
        /// <summary>
        /// Singleton reference for this script.
        /// </summary>
        private static FixedTimeSync _instance;
        #endregion

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            SceneManager.activeSceneChanged += SceneManager_activeSceneChanged;
        }

        private void Start()
        {
            DontDestroyOnLoad(this);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            base.syncInterval = _synchronizeInterval;
        }

        //Allow updating the sync interval in editor for testing.
#if UNITY_EDITOR
        private void Update()
        {
            base.syncInterval = _synchronizeInterval;
        }
#endif

        private void FixedUpdate()
        {
            FixedFrame++;
            //Prevent overflow.
            if (FixedFrame == uint.MaxValue)
                FixedFrame = 0;
        }

        /// <summary>
        /// Called when the active scene changes.
        /// </summary>
        /// <param name="arg0"></param>
        /// <param name="arg1"></param>
        private void SceneManager_activeSceneChanged(Scene arg0, Scene arg1)
        {
            //Reset frame to reduce chance of hitting uintMaxValue. Likely not needed, just in case.
            FixedFrame = 0;
        }
    }
}