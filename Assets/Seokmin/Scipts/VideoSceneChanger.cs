using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

public class VideoSceneChanger : MonoBehaviour
{
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private string nextSceneName;

    private void Start()
    {
        videoPlayer.loopPointReached += ChangeScene;
        videoPlayer.Play();
    }

    private void ChangeScene(VideoPlayer vp)
    {
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        videoPlayer.loopPointReached -= ChangeScene;
    }
}   