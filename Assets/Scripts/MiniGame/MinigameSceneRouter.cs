using UnityEngine;
using UnityEngine.SceneManagement;

public static class MinigameSceneRouter
{
    private const float attackChance = 100f;

    private const string mainScene = "DrivingScene";
    private const string zombieScene = "ZombieAttackScene";

    // 미니게임 종료 후 확률 계산
    public static void ReturnAfterMinigame()
    {
        if (Random.value * 100f < attackChance)
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            SceneManager.LoadScene(zombieScene);
        }
        else
        {
            ReturnToDriving();
        }
    }

    // 메인화면으로 바로 복귀
    public static void ReturnToDriving()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        SceneManager.LoadScene(mainScene);
    }
}