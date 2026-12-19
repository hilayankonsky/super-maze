using UnityEngine;
using UnityEngine.SceneManagement;

public class ScreenFlow : MonoBehaviour
{
     public void Play()                     // Play button → On Click () → ScreenFlow.Play
    {
        LoadingScreen.LoadScene("Level");   // loading screen until the level is ready
    }
    public void Back()                     // Back button → On Click () → ScreenFlow.Back
    {
        LoadingScreen.LoadScene("Home");    // loading screen until Home is ready
    }
}
