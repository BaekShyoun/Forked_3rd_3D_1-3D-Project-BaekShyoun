using System;
using UnityEngine;
using UnityEngine.UI;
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
        }

        // ESC 하나로 열고 닫는다. 3·2·1 도중에 누르면 IsOpen이 false라 다시 열린다.
        private void Update()
        {
            if (SimpleInput.GetKeyDown(Key.Escape) == false) return;
            if (IsOpen) Close();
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