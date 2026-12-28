using System.Collections;
using UnityEngine;

public class ZombieAttackReturn : MonoBehaviour
{
    [SerializeField]
    private ZombieAttackGameManager gameManager;

    [SerializeField]
    private float returnDelay = 2f;

    private void OnEnable()
    {
        if (gameManager != null)
            gameManager.GameEnded += HandleGameEnded;
    }

    private void OnDisable()
    {
        if (gameManager != null)
            gameManager.GameEnded -= HandleGameEnded;
    }

    private void HandleGameEnded(bool isSuccess)
    {
        StartCoroutine(ReturnRoutine());
    }

    private IEnumerator ReturnRoutine()
    {
        yield return new WaitForSecondsRealtime(returnDelay);

        MinigameSceneRouter.ReturnToDriving();
    }
}