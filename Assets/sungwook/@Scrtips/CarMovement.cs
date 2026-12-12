using UnityEngine;

namespace sungwook
{
    public class CarMovement : MonoBehaviour
    {
        [SerializeField]
        private float speed;
        [SerializeField]
        private float sideSpeed;

        public Transform targetParent;

        public Vector2 moveInput { get; private set; }
        public bool    IsMoving  => moveInput.x != 0f;

        private void Update()
        {
            Vector3 changeTrm = new Vector3(0, 0, 1) * (Time.deltaTime * speed);
            Vector3 sideMove = new Vector3(moveInput.x, 0, 0) * (Time.deltaTime * sideSpeed);

            if (targetParent != null)
            {
                targetParent.position += changeTrm + sideMove;
            }
        }

        public void SetMoveInput(Vector2 input)
        {
            moveInput = input;
        }
    }
}
