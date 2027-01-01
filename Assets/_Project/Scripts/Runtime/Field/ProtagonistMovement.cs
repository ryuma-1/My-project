using UnityEngine;

namespace Game.Field
{
    /// <summary>主人公を歩かせる。壁との当たり判定は Rigidbody2D に任せる。</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ProtagonistMovement : MonoBehaviour
    {
        [SerializeField, Tooltip("歩く速さ。1秒に進むマスの数で、0より大きい値を入れる。")]
        private float _walkSpeed = 4f;

        private Rigidbody2D _rigidbody = null!;

        /// <summary>指定した向きに歩かせる。次に呼ばれるまで歩き続けるので、止めるときは <see cref="Vector2.zero"/> を渡す。</summary>
        /// <param name="direction">歩く向き。長さは0から1で、歩く速さに掛ける。</param>
        public void Move(Vector2 direction)
        {
            _rigidbody.linearVelocity = direction * _walkSpeed;
        }

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
        }
    }
}
