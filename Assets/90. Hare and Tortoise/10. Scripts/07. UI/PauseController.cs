using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Threading;
using Cysharp.Threading.Tasks;
using Study.Utilities;
using UnityEngine.InputSystem;

namespace HareAndTortoise
{
    public class PauseController : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }
        public static bool IsMenuOpen { get; private set; }

        [SerializeField] private Button settingsButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject dim;
        [SerializeField] private GameObject pauseIcon;
        [SerializeField] private GameObject settingsPanel;

        [Header("Return to Stage Select")]
        [SerializeField] private Button stageSelectButton;
        [SerializeField] private GameObject confirmDialog;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        private CancellationTokenSource resumeCancellation;

        private bool IsOpen => settingsPanel.activeSelf;
        // 경주 씬에서 아직 결과가 나오지 않았을 때만 게임을 멈춤
        private bool CanPause =>
            RaceManager.Instance != null && 
            RaceManager.Instance.IsRaceFinished == false;

        private void Awake()
        {
            settingsButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            stageSelectButton.onClick.AddListener(OpenConfirm);
            confirmYesButton.onClick.AddListener(ReturnToStageSelect);
            confirmNoButton.onClick.AddListener(CloseConfirm);
        }

        // ESC 하나로 열고 닫는다. 3·2·1 도중에 누르면 IsOpen이 false라 다시 열린다.
        // 확인 창이 떠 있으면 확인 창만 닫는다.
        private void Update()
        {
            if (SimpleInput.GetKeyDown(Key.Escape) == false) return;
            if (confirmDialog.activeSelf) CloseConfirm();
            else if (IsOpen) Close();
            else Open();
        }

        private void OnDestroy()
        {
            CancelResume();
            if (IsPaused) Resume();
            IsMenuOpen = false;
        }

        private void Open()
        {
            CancelResume();
            
            bool pause = CanPause;
            dim.SetActive(true);
            pauseIcon.SetActive(pause);
            settingsPanel.SetActive(true);
            IsMenuOpen = true;
            settingsButton.gameObject.SetActive(false);
            // 경주 씬(튜토리얼·스테이지)에서만 스테이지 선택으로 돌아가는 버튼을 보인다.
            stageSelectButton.gameObject.SetActive(RaceManager.Instance != null);
            confirmDialog.SetActive(false);

            if (pause)
            {
                IsPaused = true;
                Time.timeScale = 0f;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Close()
        {
            confirmDialog.SetActive(false);
            dim.SetActive(false);
            pauseIcon.SetActive(false);
            settingsPanel.SetActive(false);
            IsMenuOpen = false;
            settingsButton.gameObject.SetActive(true);
            GameSettings.Save();
            
            // 타이틀 또는 결과 화면처럼 멈추지 않았떤 곳에서는 창만
            if (IsPaused == false) return;
            if (RaceManager.Instance.canStartTortoise)
                ResumeAfterCountdown().Forget();
            else Resume();
        }

        private void OpenConfirm()
        {
            confirmDialog.SetActive(true);
        }

        private void CloseConfirm()
        {
            confirmDialog.SetActive(false);
        }

        // 경주를 버리고 스테이지 선택 화면으로 간다. 멈춰 둔 시간은 먼저 되돌린다.
        private void ReturnToStageSelect()
        {
            CancelResume();
            GameSettings.Save();
            Resume();
            IsMenuOpen = false;
            SceneManager.LoadScene("70. Stage");
        }

        private void Resume()
        {
            Time.timeScale = 1f;
            IsPaused = false;
        }

        private async UniTask ResumeAfterCountdown()
        {
            resumeCancellation = new CancellationTokenSource();
            CancellationToken token = resumeCancellation.Token;
            UIController ui = RaceManager.Instance.ItemUI;

            for (int count = 3; count > 0; count--)
            {
                ui.ShowRaceText(count.ToString());
                bool canceled =
                    await UniTask.WaitForSeconds(1f, ignoreTimeScale: true, cancellationToken: token)
                        .SuppressCancellationThrow();
                if (canceled)
                {
                    if(ui!=null) ui.ShowRaceText(null);
                    return;
                }
            }
            ui.ShowRaceText(null);
            Resume();
        }
        
        private void CancelResume()
        {
            if (resumeCancellation == null) return;
            resumeCancellation.Cancel();
            resumeCancellation.Dispose();
            resumeCancellation = null;
        }
    }
}