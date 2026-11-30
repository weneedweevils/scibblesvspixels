using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public enum Scene {
    Splash_Screen, 
    Menu,
    Settings,
    Credits,
    Intructions,
    Ded, 
    End, 
    Level_1, 
    Level_2, 
    Level_3, 
    Level_4,
    Level_5,
}


public class MenuManager : MonoBehaviour, IDataPersistence
{
    [Header("Next Scene")]
    public Scene nextScene;
    public Scene currentScene;
    public bool newGame = false;
    public bool loadGame = false;
    public bool saveGame = false;
    public float transitionTime;

    [Header("References")]
    public TextMeshProUGUI text;
    public Animator transition;

    

    public void QuitGame()
    {
        StartCoroutine(LoadScene(nextScene, transition, transitionTime));
        Application.Quit();
    }

    [Header("FMOD Events")]
    public FMODUnity.EventReference hoverSFX;
    public FMODUnity.EventReference acceptSFX;
    public FMODUnity.EventReference loadSFX;
    public FMODUnity.EventReference backSFX;

  
    public void GotoScene()
    {
        if (newGame)
        {
            DataPersistenceManager.instance.NewGame();
            nextScene = Scene.Level_1;
        }
        else if (saveGame && nextScene != Scene.End)
        {
            DataPersistenceManager.instance.SaveGame();
            GameData data = DataPersistenceManager.instance.GetGameData();
            data.skipCutscene = false;
            DataPersistenceManager.instance.UpdateGame();
             // For loading game reset the speed run timer for that level
        }
        if (UpgradeManager.instance != null) UpgradeManager.CloseShop(); // Initiate close shop fadeout if present
        Debug.Log("Loading next level "+ SceneManager.GetActiveScene().name);
        StartCoroutine(LoadScene(nextScene, transition, transitionTime, reload:false));
    }

    

    public static IEnumerator LoadScene(Scene scene, Animator transition = null, float transitionTime = 0f, bool reload = false, bool saveSpecialStats = false)
    {
        PlayerInput playerInput = CustomInput.instance.playerInput;
        playerInput.DeactivateInput();

        if (transition != null)
        {
            transition.gameObject.SetActive(true);
            transition.SetTrigger("Start");
            yield return new WaitForSecondsRealtime(transitionTime);
        }
        Time.timeScale = 1;

        

        if (saveSpecialStats)
        {
            DataPersistenceManager.instance.SaveSpecialStats();
        }
        
        if (!reload)
        {
            SceneManager.LoadScene((int)scene);
           
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            
        }
          
    }

   
    public void LoadData(GameData data)
    {
        if (loadGame)
        {
            nextScene = data.scene;
        }
        PlayerInput playerInput = CustomInput.instance.playerInput;
        playerInput.ActivateInput();
        return;
    }

    public void SaveData(ref GameData data)
    {
        return;
    }

    public void ShowCredits()
    {
        nextScene = Scene.Credits;
        StartCoroutine(LoadScene(nextScene, transition, transitionTime));
    }

    public void OnHovered()
    {
        FMODUnity.RuntimeManager.PlayOneShot(hoverSFX);
    }

    public void OnHoveredExit()
    {
        return;
    }

    public void PlayAcceptSound()
    {
        FMODUnity.RuntimeManager.PlayOneShot(acceptSFX);
    }

    public void PlayLoadSound()
    {
        FMODUnity.RuntimeManager.PlayOneShot(loadSFX);
    }

    public void PlayBackSound()
    {
        FMODUnity.RuntimeManager.PlayOneShot(backSFX);
    }

}
