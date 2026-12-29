using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Field
{
    /// <summary>カメラに主人公を追わせる。マップの外が映らないよう、マップの端で止める。</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField, Tooltip("追いかける相手。")]
        private Transform _target;

        [SerializeField, Tooltip("カメラが映してよい範囲を決めるタイルマップ。画面（横20マス、縦11.25マス）以上の広さにする。")]
        private Tilemap _map;

        private Camera _camera;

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
