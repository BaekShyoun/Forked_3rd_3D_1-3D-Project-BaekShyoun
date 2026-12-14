using System.Collections.Generic;
using Study.Utilities;
using UnityEngine.InputSystem;

namespace HareAndTortoise
{
    // 아이템을 쓰는 단계
    public enum ItemPhase
    {
        Preparation, // 준비 단계(설치)
        Race,        // 경주 중(던지기·발사)
    }

    // 단계별 아이템 바의 칸 순서와 칸 번호 키
    public static class ItemSlotOrder
    {
        // 새 아이템을 만들면 쓰는 단계의 목록 맨 뒤에 추가할 것(두 단계 모두 쓰면 양쪽에)
        private static readonly ItemType[] preparationItems =
        {
            ItemType.Landmine,
            ItemType.BananaPeel,
            ItemType.Carrot,
            ItemType.Pendulum,
        };

        private static readonly ItemType[] raceItems =
        {
            ItemType.Grenade,
            ItemType.GrenadeLauncher,
            ItemType.Carrot,
        };

        // 칸 번호 순서대로의 키: 첫 칸 1 … 아홉째 칸 9, 열째 칸 0
        private static readonly Key[] slotKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0,
        };

        // 키 바꾸기를 넣으면 저장된 순서가 없을 때 쓰는 기본값이 된다.
        public static IReadOnlyList<ItemType> GetDefaultOrder(ItemPhase phase)
            => phase == ItemPhase.Preparation ? preparationItems : raceItems;

        // 이번 프레임에 누른 칸 번호 키의 칸 번호(0부터). 안 눌렀으면 -1
        public static int GetPressedSlot()
        {
            for (int i = 0; i < slotKeys.Length; i++)
            {
                if (SimpleInput.GetKeyDown(slotKeys[i])) return i;
            }
            return -1;
        }

        // 칸에 적을 키 이름. 키가 없는 칸(11번째부터)은 빈 문자열
        public static string GetKeyLabel(int slot)
            => slot < 0 || slot >= slotKeys.Length ? "" : slot == 9 ? "0" : $"{slot + 1}";
    }
}
