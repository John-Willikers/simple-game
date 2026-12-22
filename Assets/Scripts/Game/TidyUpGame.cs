using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SimpleGame
{
    /// <summary>Counts the fruit placed on tables, and shows the win screen once all fruit in the scene is placed.</summary>
    public class TidyUpGame : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        [SerializeField] GameHud hud;
        [SerializeField] GameObject winScreen;
        [SerializeField] Button playAgain;

        int total;
        int placed;

        void Start()
        {
            total = FindObjectsByType<FruitItem>(FindObjectsSortMode.None).Length;
            foreach (var table in FindObjectsByType<FruitTable>(FindObjectsSortMode.None))
            {
                table.Placed += CountPlaced;
                table.TakenOff += CountTakenOff;
            }
            playAgain.onClick.AddListener(StartNewRound);
            hud.ShowProgress(placed, total);
        }

        void CountPlaced()
        {
            placed++;
            hud.ShowProgress(placed, total);
            if (placed == total)
                Win();
        }

        void CountTakenOff()
        {
            placed--;
            hud.ShowProgress(placed, total);
        }

        void Win()
        {
            player.InputEnabled = false;
            winScreen.SetActive(true);
        }

        static void StartNewRound() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
