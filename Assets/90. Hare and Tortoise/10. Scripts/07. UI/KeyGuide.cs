using TMPro;
using UnityEngine;

namespace HareAndTortoise
{
    public class KeyGuide : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text guideText;

        private enum GuideState
        {
            None,
            Hidden,
            Preparation,
            Race,
            RaceWithGrenade,
        }

        private GuideState currentState = GuideState.None;

        private GuideState GetState()
        {
            RaceManager race = RaceManager.Instance;
            if (race == null || race.IsRaceFinished) return GuideState.Hidden;
            if(race.IsPreParing) return GuideState.Preparation;
            return race.CanAttack ? GuideState.RaceWithGrenade : GuideState.Race;
        }
        
        // 상황에 맞는 안내 글자를 만듦
        private string GetText(GuideState state)
        {
            string race = Line("WASD", "이동") + "\n" + Line("마우스", "시점") + "\n" + Line("우클릭", "천천히 보기");
            return state switch
            {
                // 숫자 키는 아이템 바 칸의 오른쪽 아래 번호를 따른다.
                GuideState.Preparation => Line("우클릭 드래그", "맵 이동") + "\n" + Line("휠", "확대·축소") + "\n" + Line("숫자 키", "아이템 고르기") + "\n" + Line("좌클릭", "아이템 설치") + "\n" + Line("아이템에 우클릭", "철거"),
                GuideState.Race => race,
                GuideState.RaceWithGrenade => race + "\n" + Line("숫자 키 · F", "무기 들기·넣기") + "\n" + Line("휠", "무기 바꾸기") + "\n" + Line("우클릭 + 좌클릭", "던지기·쏘기"),
                _ => string.Empty,
            };
        }

        // 키는 금색, 설명은 기본색(크림색)으로 한 줄을 만듦
        private string Line(string key, string description)
        {
            return $"<color=#E0B16A>{key}</color>  {description}";
        }
        
        private void Update()
        {
            GuideState state = GetState();
            
            if (state == currentState) return;

            currentState = state;
            panel.SetActive(state != GuideState.Hidden);
            guideText.text = GetText(state);
        }
    }
}