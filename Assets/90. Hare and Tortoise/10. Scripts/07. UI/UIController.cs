// *추후 확인
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace HareAndTortoise
{
    public class UIController : MonoBehaviour
    {
        // 아이템 바 칸 하나를 이루는 그림과 글자
        [Serializable]
        private class ItemSlotView
        {
            public Image background;
            public Image icon;
            public TMP_Text countText;
            public TMP_Text keyText;
            public Outline selectOutline; // 고른 칸에 켜는 금색 테두리
        }

        [Header("Item Bar")]
        [SerializeField] private GameObject itemBar;
        [SerializeField] private ItemSlotView[] itemSlots;
        [SerializeField] private Button leftArrowButton;
        [SerializeField] private Button rightArrowButton;
        [SerializeField] private TMP_Text itemNameText;
        [Header("Item Icons")]
        [SerializeField] private Sprite grenadeIcon;
        [SerializeField] private Sprite landmineIcon;
        [SerializeField] private Sprite launcherIcon;
        [SerializeField] private Sprite bananaIcon;
        [SerializeField] private Sprite carrotIcon;
        [SerializeField] private Sprite pendulumIcon;
        [SerializeField] private Sprite lockIcon;
        [Header("Item Slot Colors")]
        [SerializeField] private Color itemIconColor = new Color(0.878f, 0.694f, 0.416f);
        [SerializeField] private Color itemSlotColor = new Color(0.192f, 0.294f, 0.239f);
        [SerializeField] private Color lockIconColor = new Color(0.4f, 0.482f, 0.408f);
        [SerializeField] private Color lockSlotColor = new Color(0.149f, 0.224f, 0.184f);
        [Header("Result")]
        [SerializeField] private GameObject resultImage;
        [SerializeField] private GameObject resultBackdrop;
        [SerializeField] private TMP_Text resultText;
        [Header("Preparation")]
        [SerializeField] private Button readySkipButton;
        [SerializeField] private TMP_Text preparationTimeText;
        [Header("Race")]
        [SerializeField] private TMP_Text raceText;
        [SerializeField] private GameObject tutorialSubtitlePanel;
        [SerializeField] private TMP_Text tutorialSubtitleText;
        private CancellationTokenSource subtitleCancellation;
        private int displayedPreparationSeconds = -1;

        // 지금 바에 보여 주는 단계와 그 단계의 아이템(칸 순서대로)
        private ItemPhase? shownPhase;
        private List<ItemType> slotItems = new List<ItemType>();
        // 바의 맨 왼쪽 칸에 보이는 아이템 번호. 화살표로 한 칸씩 민다.
        private int firstVisibleSlot;
        // 단계별로 마지막에 고른 아이템. 고른 적이 없으면 그 단계의 첫 아이템
        private readonly Dictionary<ItemPhase, ItemType> selectedItems = new Dictionary<ItemPhase, ItemType>();

        private void Start()
        {
            resultImage.SetActive(false);
            resultBackdrop.SetActive(false);
            readySkipButton.gameObject.SetActive(RaceManager.Instance.CanSkipPreparation);
            RefreshPreparationTime();
            UpdateItemBar();
        }
        
        private void LateUpdate()
        {
            UpdateItemBar();

            bool showReady = RaceManager.Instance.CanSkipPreparation;
            if (readySkipButton.gameObject.activeSelf != showReady)
                readySkipButton.gameObject.SetActive(showReady);
            if (showReady) RefreshPreparationTime();
        }

        private void RefreshPreparationTime()
        {
            int seconds = Mathf.CeilToInt(RaceManager.Instance.PreparationRemaining);
            if (displayedPreparationSeconds == seconds) return;
            displayedPreparationSeconds = seconds;
            preparationTimeText.SetText("준비 시간 {0}초", seconds);
        }

        public void ShowRaceText(string message)
        {
            bool show = string.IsNullOrEmpty(message) == false;
            if (show)
            {
                raceText.fontSize = message == "Start!" || int.TryParse(message, out _) ? 88f : 36f;
                raceText.SetText(message);
            }
            raceText.gameObject.SetActive(show);
        }

        #region Item Bar

        // 공격할 수 있는 스테이지에서 결과가 나오기 전까지 바를 보여 주고,
        // 준비 단계 ↔ 경주 중이 바뀌면 그 단계의 아이템으로 다시 채운다.
        private void UpdateItemBar()
        {
            bool showBar = RaceManager.Instance.CanAttack && RaceManager.Instance.IsRaceFinished == false;
            if (itemBar.activeSelf != showBar) itemBar.SetActive(showBar);

            ItemPhase phase = RaceManager.Instance.IsPreParing ? ItemPhase.Preparation : ItemPhase.Race;
            if (shownPhase == phase) return;

            shownPhase = phase;
            slotItems = RaceManager.Instance.GetSlotItems(phase);
            firstVisibleSlot = 0;
            ScrollToSelected();
            RefreshItemBar();
        }

        // 아이템 수가 바뀔 때(사용·철거) RaceManager가 부른다.
        public void RefreshCounts()
        {
            if (shownPhase == null) return;
            RefreshItemBar();
        }

        // 준비 단계(설치 아이템)와 경주 중(무기)에서 고른 아이템을 기억하고 그 칸을 강조한다.
        public void ShowSelectedItem(ItemPhase phase, ItemType item)
        {
            selectedItems[phase] = item;
            if (shownPhase != phase) return;
            ScrollToSelected();
            RefreshItemBar();
        }

        // ◀ 버튼: 바를 한 칸 왼쪽으로 민다.
        public void OnItemBarLeft() => ScrollItemBar(-1);

        // ▶ 버튼: 바를 한 칸 오른쪽으로 민다.
        public void OnItemBarRight() => ScrollItemBar(1);

        private void ScrollItemBar(int direction)
        {
            int next = Mathf.Clamp(firstVisibleSlot + direction, 0, MaxFirstVisibleSlot);
            if (next == firstVisibleSlot) return;
            firstVisibleSlot = next;
            RefreshItemBar();
            SoundManager.Play(SoundEffect.UIClick);
        }

        // 아이템이 칸 수보다 많을 때만 0보다 커진다.
        private int MaxFirstVisibleSlot => Mathf.Max(0, slotItems.Count - itemSlots.Length);

        // 이 단계에서 고른 아이템의 칸 번호. 고른 적이 없거나 바에 없으면 첫 칸(아이템이 없으면 -1)
        private int GetSelectedSlot()
        {
            if (shownPhase != null && selectedItems.TryGetValue(shownPhase.Value, out ItemType item))
            {
                int slot = slotItems.IndexOf(item);
                if (slot >= 0) return slot;
            }
            return slotItems.Count > 0 ? 0 : -1;
        }

        // 고른 칸이 화면 밖에 있으면 보이도록 바를 민다.
        private void ScrollToSelected()
        {
            int selected = GetSelectedSlot();
            if (selected < 0) return;
            if (selected < firstVisibleSlot) firstVisibleSlot = selected;
            else if (selected >= firstVisibleSlot + itemSlots.Length)
                firstVisibleSlot = selected - itemSlots.Length + 1;
        }

        // 보이는 칸 7개를 아이템 칸 또는 자물쇠 칸으로 다시 그린다.
        private void RefreshItemBar()
        {
            int selected = GetSelectedSlot();
            for (int i = 0; i < itemSlots.Length; i++)
            {
                int slot = firstVisibleSlot + i;
                ItemSlotView view = itemSlots[i];
                bool hasItem = slot < slotItems.Count;

                view.background.color = hasItem ? itemSlotColor : lockSlotColor;
                view.icon.sprite = hasItem ? GetItemIcon(slotItems[slot]) : lockIcon;
                view.icon.color = hasItem ? itemIconColor : lockIconColor;
                view.countText.text = hasItem ? $"{RaceManager.Instance.GetItemCount(slotItems[slot])}" : "";
                view.keyText.text = hasItem ? ItemSlotOrder.GetKeyLabel(slot) : "";
                view.selectOutline.enabled = hasItem && slot == selected;
            }

            itemNameText.text = selected >= 0 ? GetItemName(slotItems[selected]) : "";
            // 아이템이 칸을 다 채우지 못하면 두 화살표 모두 어둡게 꺼진다.
            leftArrowButton.interactable = firstVisibleSlot > 0;
            rightArrowButton.interactable = firstVisibleSlot < MaxFirstVisibleSlot;
        }

        private Sprite GetItemIcon(ItemType item) => item switch
        {
            ItemType.Grenade => grenadeIcon,
            ItemType.Landmine => landmineIcon,
            ItemType.GrenadeLauncher => launcherIcon,
            ItemType.BananaPeel => bananaIcon,
            ItemType.Carrot => carrotIcon,
            ItemType.Pendulum => pendulumIcon,
            _ => lockIcon,
        };

        private string GetItemName(ItemType item) => item switch
        {
            ItemType.Grenade => "수류탄",
            ItemType.Landmine => "지뢰",
            ItemType.GrenadeLauncher => "유탄 발사기",
            ItemType.BananaPeel => "바나나 껍질",
            ItemType.Carrot => "수상한 당근",
            ItemType.Pendulum => "진자",
            _ => "",
        };

        #endregion
        
        public void ShowResult(string message)
        {
            StopTutorialSubtitles();
            resultText.SetText(message);
            resultBackdrop.SetActive(true);
            resultImage.SetActive(true);
        }

        // 준비 안내에서 경주 안내로 바뀌면 이전 자막을 취소하고 새 순서를 시작한다.
        public void ShowTutorialSubtitles(params string[] messages)
        {
            StopTutorialSubtitles();
            // 씬이 끝나면 OnDestroy에서 취소하므로 별도의 연결 토큰은 필요 없다.
            subtitleCancellation = new CancellationTokenSource();
            _ = PlayTutorialSubtitles(messages, subtitleCancellation.Token);
        }

        private async UniTaskVoid PlayTutorialSubtitles(string[] messages, CancellationToken token)
        {
            tutorialSubtitlePanel.SetActive(true);
            for (int i = 0; i < messages.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                await TextManager.SetMessageAsync(tutorialSubtitleText, messages[i], 3f, token);
            }
            tutorialSubtitlePanel.SetActive(false);
        }

        private void StopTutorialSubtitles()
        {
            if (subtitleCancellation != null)
            {
                subtitleCancellation.Cancel();
                subtitleCancellation.Dispose();
                subtitleCancellation = null;
            }
            if (tutorialSubtitleText != null) TextManager.SetMessage(tutorialSubtitleText, false);
            if (tutorialSubtitlePanel != null) tutorialSubtitlePanel.SetActive(false);
        }

        private void OnDestroy()
        {
            StopTutorialSubtitles();
        }
        
        public void OnReadySkip()
        {
            // Enter 등의 UI Submit이 아니라 실제 마우스 클릭으로만 준비시간을 건너뛴다.
            if (Mouse.current == null || Mouse.current.leftButton.wasReleasedThisFrame == false) return;
            if (RaceManager.Instance.CanSkipPreparation == false) return;
            RaceManager.Instance.SkipPreparation();
            readySkipButton.gameObject.SetActive(false);
        }

        public void OnResultYes()
        {
            RaceManager.Instance.OnResultYes();
        }

        public void OnResultNo()
        {
            RaceManager.Instance.OnResultNo();
        }
    }
}
