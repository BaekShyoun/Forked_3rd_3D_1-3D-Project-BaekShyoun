using UnityEngine;

namespace HareAndTortoise
{
    // 진자 등에 맞았을 때 살짝 밀리는 처리
    public partial class TortoiseController
    {
        // 밀리는 속도. 맞은 순간 가장 빠르고 일정하게 줄어 0이 된다.
        private Vector3 pushVelocity;
        private float pushDeceleration;

        // direction 쪽으로 duration초 동안 distance만큼 미끄러지듯 밀린다(순간이동하지 않게).
        public void ApplyPush(Vector3 direction, float distance, float duration)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f || distance <= 0f || duration <= 0f) return;
            // 일정하게 줄어드는 속도로 duration 동안 distance를 가려면 처음 속도는 2 × distance / duration
            float startSpeed = 2f * distance / duration;
            pushVelocity = direction.normalized * startSpeed;
            pushDeceleration = startSpeed / duration;
        }

        // 입력과 상관없이 밀리는 만큼 움직인다. 일시정지 중엔 Update가 돌지 않아 같이 멈춘다.
        private void UpdatePush()
        {
            if (pushVelocity == Vector3.zero) return;
            transform.position += pushVelocity * Time.deltaTime;
            pushVelocity = Vector3.MoveTowards(pushVelocity, Vector3.zero, pushDeceleration * Time.deltaTime);
        }
    }
}
