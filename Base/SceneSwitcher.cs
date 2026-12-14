using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>执行本机场景加载；是否允许开始由房主会话决定。</summary>
public class SceneSwitcher : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private MainMenuUI mainMenuUI;
    [SerializeField] private AudioListener menuAudioListener;
    //让 SceneSwitcher 暴露正在进行的加载操作
    public AsyncOperation GameLoadOperation { get; private set; }

    /// <summary>供开始按钮调用；加载成功后由 Server 的 sceneLoaded 回调绑定世界。</summary>
    public void StartGame(Action onLoaded = null)
    {
        StartCoroutine(LoadScene(onLoaded));
    }
    private IEnumerator LoadScene(Action onLoaded)
    {
        mainMenuUI.ShowLoading();
        yield return null; // 先让这一帧有机会画出 Loading

        if (menuAudioListener != null) menuAudioListener.enabled = false;

        AsyncOperation operation = SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Additive);
        GameLoadOperation = operation;

        while (!operation.isDone)
        {
            // 将 Unity 的预加载进度（0～0.9）换算成 0～1
            mainMenuUI.SetLoadingProgress(Mathf.Min(operation.progress / 0.9f, 0.99f));
            yield return null;
        }

        mainMenuUI.SetLoadingProgress(1f);
        onLoaded?.Invoke(); // 如果调用方传了方法，就在加载完成后执行它
    }

    //尝试将gameScene设为当前活动场景，卸载mainMenuScene
    public bool TryEnterGame()
    {
        Scene menuScene = gameObject.scene;
        Scene gameScene = SceneManager.GetSceneByName(gameSceneName);

        if (!gameScene.IsValid() || !gameScene.isLoaded) return false;
        if (!SceneManager.SetActiveScene(gameScene)) return false;

        SceneManager.UnloadSceneAsync(menuScene);
        return true;
    }
}
