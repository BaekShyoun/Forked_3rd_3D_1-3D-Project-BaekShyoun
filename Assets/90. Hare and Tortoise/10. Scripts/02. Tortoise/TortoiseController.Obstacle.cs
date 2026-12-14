using UnityEngine;

namespace HareAndTortoise
{
    // 거북이는 위치를 직접 옮겨 움직여서 물리로 막히지 않는다.
    // 그래서 TortoiseObstacle이 붙은 콜라이더와 겹치면 겹친 만큼 옆으로 밀어낸다.
    public partial class TortoiseController
    {
        private readonly Collider[] obstacleHits = new Collider[8];
        // 거북이 몸 판정 캡슐(모델에 붙은 트리거). 장애물과 겹친 깊이를 잴 때 쓴다.
        private CapsuleCollider bodyCollider;

        private void ResolveObstacles()
        {
            if (bodyCollider == null)
            {
                bodyCollider = FindBodyCollider();
                if (bodyCollider == null) return;
            }

            Bounds bounds = bodyCollider.bounds;
            int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, obstacleHits,
                Quaternion.identity, ~0, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider obstacle = obstacleHits[i];
                if (obstacle.TryGetComponent(out TortoiseObstacle _) == false) continue;

                Transform body = bodyCollider.transform;
                if (Physics.ComputePenetration(bodyCollider, body.position, body.rotation,
                        obstacle, obstacle.transform.position, obstacle.transform.rotation,
                        out Vector3 direction, out float distance) == false) continue;

                // 위아래로는 밀지 않는다(땅에 묻히거나 뜨지 않게).
                direction.y = 0f;
                transform.position += direction * distance;
            }
        }

        // 결승선이 거북이로 알아보는 몸 캡슐(태그 Tortoise). 손에 든 당근 캡슐 등과 헷갈리지 않게 태그로 고른다.
        private CapsuleCollider FindBodyCollider()
        {
            foreach (CapsuleCollider capsule in GetComponentsInChildren<CapsuleCollider>())
            {
                if (capsule.CompareTag("Tortoise")) return capsule;
            }
            return null;
        }
    }
}
