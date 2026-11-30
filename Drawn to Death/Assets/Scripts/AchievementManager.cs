using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pause;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

public class AchievementManager: Singleton<AchievementManager>, IDataPersistence
{
  public RunStats stats = new RunStats();
  public SpeedRunTimer runTimer = new SpeedRunTimer();


    // Start recording the stats
   public void StartNewRun()
    {
        stats.Reset();
    }


    public void LoadData(GameData data)
    {
        stats.enemiesKilled["crab"] = data.gdCrabDeaths;
        stats.enemiesKilled["knight"] = data.gdKnightDeaths;
        stats.enemiesKilled["cubie"] = data.gdCubieDeaths;
        stats.enemiesKilled["snek"] = data.gdsnekDeaths;
        stats.enemiesKilled["hopper"] = data.gdHoppperDeaths;
        stats.enemiesKilled["bars"] = data.gdBarsDeaths;
        stats.deaths = data.playerDeaths;
        stats.damageTaken = data.damageTaken;
        stats.knightBeat = data.knightBeat;
        stats.enemyRevived = data.enemyRevived;
        stats.totalUpgrades = 0;
        for(int i = 0; i<data.upgradeLevels.Count(); i++)
        {
           stats.totalUpgrades = stats.totalUpgrades + data.upgradeLevels[i];
           stats.IsMaxedOut();
        }
    }

    // Stats that are reset after death
    public void SaveData(ref GameData data)
    {
        data.gdCrabDeaths=stats.enemiesKilled["crab"];
        data.gdKnightDeaths= stats.enemiesKilled["knight"];
        data.gdCubieDeaths=stats.enemiesKilled["cubie"];
        data.gdsnekDeaths =  stats.enemiesKilled["snek"];
        data.gdHoppperDeaths = stats.enemiesKilled["hopper"];
        data.gdBarsDeaths =  stats.enemiesKilled["bars"];
       
    }

    // Stats like death are counted during death
    public void SaveSpecialStats(ref GameData data)
    {   
        data.playerDeaths = stats.deaths;
        data.damageTaken = stats.damageTaken;
        data.knightBeat = stats.knightBeat;
        data.enemyRevived = stats.enemyRevived;
    }


}



[System.Serializable]
public class RunStats{

    public Dictionary<string, int> enemiesKilled= new Dictionary<String, int>()
    {
      ["crab"] = 0,
      ["cubie"] = 0,
      ["knight"] = 0,
      ["hopper"] = 0,
      ["bars"] = 0,
      ["snek"] = 0,
    };


    // Not saved kept concurrently
    public Dictionary<string, int> enemiesRevived= new Dictionary<String, int>()
    {
      ["crab"] = 0,
      ["cubie"] = 0,
      ["knight"] = 0,
      ["hopper"] = 0,
      ["snek"] = 0,
    };


    public int alliesRevived;
    public float timeSurvived;
    public int upgrades_earned;
    public int deaths;
    public int revived_enemyType;
    public bool damageTaken;
    public bool enemyRevived;
    public bool knightBeat;
    public int totalUpgrades;
    public bool maxedOut;


     public int EnemiesKilled()
    {
        int enemiesKilledInt = enemiesKilled["crab"] + enemiesKilled["cubie"] + enemiesKilled["hopper"] + enemiesKilled["knight"] + enemiesKilled["snek"] ;
        return enemiesKilledInt;
    }

       // Used for checking one achievment
    public void incrementEnemiesRevived(Enum enumtype)
    {
         var enemyType = enumtype.ToString().ToLower();
        enemiesRevived[enemyType] += 1;
        if(enemiesRevived.Values.All(value => value > 0)){
            Debug.Log("UNLOCKED FULL HOUSE");
            SteamManager.instance.Unlock("FULLHOUSE");
        }
    }

    public void DecrementEnemiesRevived(Enum enumtype)
    {

        Debug.Log("reduceing allies revived");

         var enemyType = enumtype.ToString().ToLower();
         if(enemiesRevived[enemyType]>0){
            enemiesRevived[enemyType] -= 1;
         }
        foreach(KeyValuePair<string, int> entry in enemiesRevived)
        {
            if(entry.Key == enemyType && entry.Value > 0){
                Debug.Log("Removed "+entry.Key + " current amount is "+ entry.Value);

            }
        }
    }

    public void IncrementEnemieskilled(Enum enumtype)
    {   
        var enemyType = enumtype.ToString().ToLower();
        enemiesKilled[enemyType] += 1;
        foreach(KeyValuePair<string, int> entry in enemiesKilled)
        {
            if(entry.Key == enemyType){
                Debug.Log(entry);
            }
        }
    }

    public void ShowEnemiesKilled()
    {
        Debug.Log("Enemies killed");
         foreach(KeyValuePair<string, int> entry in enemiesKilled)
        {
            Debug.Log(entry);
        }
    }


    public void IncrementDeaths()
    {
        deaths = deaths + 1;
    }

    // Used for checking three achievements
    public void GameBeat(){

            SteamManager.instance.Unlock("OODLER_DEFEATED");
            if (!damageTaken)
            {
                 SteamManager.instance.Unlock("UNTOUCHABLE");
            }
            if(deaths == 0)
            {
                 SteamManager.instance.Unlock("FINISH_GAME_NO_DEATH");
            }
            if (!enemyRevived)
            {
                 SteamManager.instance.Unlock("NECRO_NO_MANCY");
            }
    }

    public void IsMaxedOut()
    {
        if(totalUpgrades == 20)
        {
             SteamManager.instance.Unlock("MAXED");
        }
    }

    public void KnightBeat(){
        if(!knightBeat){
            knightBeat = true;
            Debug.Log("Beat the knight");
            DataPersistenceManager.instance.SaveSpecialStats();
            SteamManager.instance.Unlock("KNIGHTY_KNIGHT");
        }
    }

    public void TakenDamage()
    {
        if(!damageTaken){
            damageTaken = true;
            Debug.Log("Damage Taken asfbjinbiasfubuiasf");
            DataPersistenceManager.instance.SaveSpecialStats();
        }
    }

    public void EnemyRevived()
    {
        if (!enemyRevived)
        {
            enemyRevived = true;
            Debug.Log("EnemyRevived: Achievement cancelled");
            DataPersistenceManager.instance.SaveSpecialStats();
        }
    }
     
    public void Reset()
    {
       alliesRevived = 0;
       timeSurvived = 0f;
       upgrades_earned = 0;
       deaths = 0;
       totalUpgrades = 0;
       maxedOut = false;
       damageTaken = false;
       enemyRevived = false;
       knightBeat = false;
       enemiesKilled= new Dictionary<string, int>()
        {
        ["crab"] = 0,
        ["cubie"] = 0,
        ["knight"] = 0,
        ["hopper"] = 0,
        ["bars"] = 0,
        ["snek"] = 0,
        };

        enemiesRevived= new Dictionary<string, int>()
        {
        ["crab"] = 0,
        ["cubie"] = 0,
        ["knight"] = 0,
        ["hopper"] = 0,
        ["bars"] = 0,
        ["snek"] = 0,
        };


    }



   

}


// A bit too complicated will mess around with more later
public class SpeedRunTimer
{
    public Dictionary<string, float> checkpoints= new Dictionary<string, float>();
    public float elapsedTime = 0f;
    private bool paused =  true;
    private bool finished;
   

    public float GetCurrentTime()
    {
        return elapsedTime;
    }

    public void UpdateTimer(){
        if (!paused)
        {
            elapsedTime += Time.deltaTime;
        }

        
    }

    public void PauseRun()
    {
        if (!paused)
        {
            Debug.Log("TIMER: RunTimer Paused at: "+ elapsedTime);
        }
        paused = true;
    }

    public void UnPauseRun()
    {
        if (paused)
        {
              Debug.Log("TIMER: UNPAUSING at: "+ elapsedTime);
            paused = false;
         
        }
         
    }

    public void LoadRunElapsedTime()
    {
        
        
        try{
        elapsedTime = checkpoints[SceneManager.GetActiveScene().name];
        }
        catch( KeyNotFoundException)
        {
            
            Debug.Log("TIME FOR " + SceneManager.GetActiveScene().name + " Not found Creating new time" );
        }
         
        
    }
    
    public void AddCheckpoint()
    {
        checkpoints[SceneManager.GetActiveScene().name] = elapsedTime;
        foreach(KeyValuePair<string, float> entry in checkpoints)
        {
            Debug.Log("TIMER: Checkpoint" + entry);
        }
    }
    public void Reset()
    {
        elapsedTime = 0f;
        checkpoints = new Dictionary<string, float>();
        Debug.Log("TIMER: Resetting Timer...");
    }

    
}




