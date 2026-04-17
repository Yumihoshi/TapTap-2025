using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartGameButton : MonoBehaviour
{
    public Button startButton;

    void Start()
    {
        if (startButton == null)
        {
            startButton = GetComponent<Button>();
        }
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartGame);
        }
        else
        {
            Debug.LogError("StartGameButton: 未找到按钮组件！");
        }
    }

    void OnStartGame()
    {
        // 在这里编写你的开始游戏逻辑
        Debug.Log("游戏开始！");
        // 例如：加载场景、初始化数据等
        SceneManager.LoadScene(2);
    }
}
