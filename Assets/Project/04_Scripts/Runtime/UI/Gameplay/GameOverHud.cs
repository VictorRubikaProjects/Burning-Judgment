using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class GameOverHud : MonoBehaviour
{
    [SerializeField] private Button buttonMenu;
    [SerializeField] private Button buttonRestart;

    private GameService m_gameService;

    private void Awake()
    {
        m_gameService = ServiceLocator.Get<GameService>();

        buttonMenu.onClick.AddListener(LoadMenu);
        buttonRestart.onClick.AddListener(LoadRestart);

        SetButtonsInteractable(true);
    }

    private void LoadMenu()
    {
        SetButtonsInteractable(false);
        m_gameService.LoadMenuFromGameplay().Forget();
    }

    private void LoadRestart()
    {
        SetButtonsInteractable(false);
        m_gameService.StartGameFromGameOver().Forget();
    }

    private void SetButtonsInteractable(bool state)
    {
        buttonMenu.interactable = state;
        buttonRestart.interactable = state;
    }
}