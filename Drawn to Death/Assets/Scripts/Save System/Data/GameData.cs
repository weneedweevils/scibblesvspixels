using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class GameData
{
    public bool skipCutscene;
    public bool skipTutorial;
    public Scene scene;
    public Vector3 playerPosition;
    public List<int> upgradeLevels;
    public int currency;
    public int gdCrabDeaths;
    public int gdKnightDeaths;
    public int gdCubieDeaths;
    public int gdsnekDeaths;
    public int gdHoppperDeaths;
    public int gdBarsDeaths;
    public int playerDeaths;
    public bool gameBeat;
    public bool damageTaken;
    public bool knightBeat;
    public bool enemyRevived;
    public bool maxedOut;
    
    public GameData(bool tutorial)
    {
        skipCutscene = false;
        skipTutorial = tutorial;
        scene = Scene.Level_1;
        playerPosition = Vector3.zero;
        upgradeLevels = new List<int>();
        currency = 0;
        gdCrabDeaths = 0;
        gdKnightDeaths = 0;
        gdCubieDeaths = 0;
        gdHoppperDeaths = 0;
        gdsnekDeaths = 0;
        gdBarsDeaths = 0;
        playerDeaths = 0;
        damageTaken = false;
        knightBeat = false;
        enemyRevived = false;
        maxedOut = false;

    }
}


