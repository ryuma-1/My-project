using UnityEngine;
using UnityEngine.Tilemaps;
using VContainer;

namespace Game.Field
{
    /// <summary>カメラに主人公を追わせる。マップの外が映らないよう、マップの端で止める。</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        private Camera _camera = null!;
        private Transform _target = null!;
        private Tilemap _map = null!;

        /// <summary>VContainer が依存を渡す。</summary>
        /// <param name="protagonist">追いかける主人公。</param>
        /// <param name="map">カメラが映してよい範囲を決めるタイルマップ。画面以上の広さがいる。</param>
        [Inject]
        public void Construct(ProtagonistMovement protagonist, Tilemap map)
        {
            _target = protagonist.transform;
            _map = map;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            var halfView = new Vector2(_camera.orthographicSize * _camera.aspect, _camera.orthographicSize);
            Bounds map = _map.localBounds;
            Vector2 min = (Vector2)_map.transform.TransformPoint(map.min) + halfView;
            Vector2 max = (Vector2)_map.transform.TransformPoint(map.max) - halfView;

            transform.position = new Vector3(
                Mathf.Clamp(_target.position.x, min.x, max.x),
                Mathf.Clamp(_target.position.y, min.y, max.y),
                transform.position.z);
        }
    }
}
