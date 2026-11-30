using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SteamManager: MonoBehaviour
{
    public static SteamManager instance;

    public enum Achievments{FINISH_GAME_NO_DEATH,GETSOUL};
    private uint appID = 3048510;
    private int totalno = 1;
    private bool connected = false;
    

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;

            DontDestroyOnLoad(this.gameObject);
            
        }
    }
    // Start is called before the first frame update
    void Start()
    {
        try
        {
            Steamworks.SteamClient.Init(appID);
            connected = true;
            Debug.Log(Steamworks.SteamClient.Name);
            //Steamworks.SteamUserStats.ResetAll(true);

           
        }
        catch(System.Exception e)
        {
            Debug.Log(e);
            connected = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (connected)
        {
            Steamworks.SteamClient.RunCallbacks();
        }
    }

    public void DisconnectSteamworks()
    {
           Steamworks.SteamClient.Shutdown();
    }

    public void Unlock(string name)
    {
        if (connected)
        {
            var ach = new Steamworks.Data.Achievement(name);
            ach.Trigger();
            Debug.Log("Achievement Triggered");
            
        }
        else
        {
            Debug.Log("Not connected");
        }
    }



    // private void ResetAchievments()
    // {
    //     for(int i = 0; i<2; i++)
    //     {
    //         var ach = new Steamworks.Data.Achievement(achievment.ToString());
    //     }
    // }
}
