using UnityEngine;
using TMPro;

public class ResultPanelController : MonoBehaviour
{
    [Header("게임 매니저")]
    [SerializeField]
    private ZombieAttackGameManager gameManager;

    [Header("결과창 UI")]
    [SerializeField]
    private GameObject resultPanel;

    [SerializeField]
    private TMP_Text resultText;

    private void Start()
    {
        resultPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (gameManager != null)
            gameManager.GameEnded += ShowResult;
    }

    private void OnDisable()
    {
        if (gameManager != null)
            gameManager.GameEnded -= ShowResult;
    }

    private void ShowResult(bool isSuccess)
    {
        resultPanel.SetActive(true);

        if (isSuccess)
        {
            resultText.text = "생존 성공!";
        }
        else
        {
            resultText.text = "생존 실패!";
        }
    }

    public void OnConfirmClick()
    {
        MinigameSceneRouter.ReturnToDriving();
    }
}