using FMOD.Studio;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class Credits : MonoBehaviour
{
    public GameObject credits;
    public float scrollSpeed = 1.5f; // Speed for credits from menu (Speed on credits from end cutscene = 80)
    public UnityEngine.UI.Button menuButton;
    public GameObject weevil;
    PlayerInput playerInput;

    private void Start()
    {
        Debug.Log("Started");
        playerInput = CustomInput.instance.playerInput;
        
    }



    // Update is called once per frame
    void FixedUpdate()
    {
        if (credits.GetComponent<RectTransform>().anchoredPosition.y < credits.GetComponent<RectTransform>().rect.height + Screen.height)
        {
            credits.transform.position += scrollSpeed * Vector3.up * Time.deltaTime * Screen.height;
             if (playerInput.actions["ScrollFaster"].IsPressed())
            {
            Debug.Log("BUTTON PRESSED");
            credits.transform.position += scrollSpeed * 3 * Vector3.up * Time.deltaTime * Screen.height;
            }
        }
        else
        {
            credits.SetActive(false);
            weevil.SetActive(true);
        }
       
    }
}
