using System;
using UnityEngine;
using System.Collections.Generic;

namespace HareAndTortoise
{
    [Serializable]
    public struct ItemAllowance
    {
        [SerializeField] private ItemType item;
        [SerializeField, Min(0)] private int count;

        public ItemType Item => item;
        public int Count => count;
    }

    [CreateAssetMenu(fileName = "Stage Rule", menuName = "Hare and Tortoise/Stage Rule")]
    public class StageRule : ScriptableObject
    {
        [Header("Preparation")]
        [SerializeField, Min(0f)] private float prepareDuration = 60f;

        [Header("Items")]
        [SerializeField] private ItemAllowance[] items;
        
        [Header("Hare")]
        [SerializeField, Min(0f)] private float hareSpeed = 5f;
        [SerializeField, Min(0f)] private float wakeUpDuration = 10f; // 기상까지 걸리는 시간
        [SerializeField, Min(0)] private int returnSearchRange = 8;
        
        public float PrepareDuration => prepareDuration;
        public IReadOnlyList<ItemAllowance> Items => items;
        public float HareSpeed => hareSpeed;
        public float WakeUpDuration => wakeUpDuration;
        public int ReturnSearchRange => returnSearchRange;
    }
}