/*  References:
*      - Youtube: Creating 2D Player Movement for Isometric Games with Unity 2018.3! (Tutorial)
*          - By: Unity
*          - Link: https://www.youtube.com/watch?v=tywt9tOubEY
*          
*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Xml.Serialization;
//using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static System.Net.Mime.MediaTypeNames;
using static System.TimeZoneInfo;
using Cursor = UnityEngine.Cursor;

public class PlayerMovement : Singleton<PlayerMovement>, IDataPersistence
{
    //Movement Checks
    [Header("Physics")]
    public VariableStat accelerationCoefficient;   //how quickly it speeds up
    public VariableStat maxVelocity;               //how fast it can go horizontally
    public float friction;                  //how quickly it slows down
    public float speedModifier;             //modifiers applied to the player (affects maxVelocity)

    //Dash
    [Header("Dash")]
    public bool dashEnabled;
    public float dashBoost;
    public float dashCooldown = 2f;
    public float dashDuration;
    public CooldownTimer dashTimer;
    public UnityEngine.UI.Slider dashBar;
    private CooldownBarBehaviour dashCooldownBar;
    private UnityEngine.UI.Image dashNotifier;
    private bool activatedDashNotifier = false;

    //Animations
    [HideInInspector] public Animator animator;
    private SpriteRenderer sprite;
    public Attack weapon { get; private set; }

    //Recall
    [Header("Recall")]
    private float recallDuration = 115f/60f; 
    public float recallCooldown;
    public RallyBuff rallyEffect;

    [SerializeField] private SpriteRenderer pencil;
    private GameObject[] enemies;
    public CooldownTimer recallTimer;
    public UnityEngine.UI.Slider recallBar;
    private CooldownBarBehaviour recallCooldownBar;
    
    
    private UnityEngine.UI.Image recallNotifier;
    private bool activatedRecallNotifier = false;

    //camera 
    private Camera cam;
    private float targetZoom;
    //private float zoomFactor = 0.5f;
    private static float noZoom;
    [HideInInspector] public bool animationDone = true;

    //Physics info
    private Vector2 velocity, acceleration, accelerationCorrected, directionalInput, accelerationNormalized;
   

    Rigidbody2D rbody;
    BoxCollider2D boxCollider;
    private bool boxColliding = false;

    // Used to determine if timeline is active
    [Header("Cutscene")]
    public bool timelinePlaying = false;

    // Health
    [Header("Player Stats")]
    public float health;
    private float previousHealth;
    public float maxHealth;
    public float invincibilityDuration;
    public HealthBarBehaviour healthBar;
    [Range(0, 1)]
    public float abilityDamageReduction = 0.1f;
    [HideInInspector] public VariableStat incomingDamage;
    public bool canHeal = true;

    [Header("Other")]
    [SerializeField] private GameObject hud;
    public GameObject pauseUi;
    private GameObject panel; // This is the panel that contains in image whose color can be changed to simulate a damage effect
    private UnityEngine.UI.Image restricted;
    private GameObject lifestealOrb;
    private bool orb = false;
    private CooldownTimer lifestealEndTimer;
    public GameObject volumeControllerObject;
    private VolumeController volumeController;

    public Animator CameraReference;
    public Animator HealthBarReference;
    private PlayerSFX playerSFX;

    //Invincibility Frames
    public CooldownTimer invincibilityTimer;
    private UnityEngine.UI.Image damageScreen;
    private bool hit = false;
    private SpriteRenderer eraser;

    // Oodler Invincibility 
    public bool oodlerCooldown = false;

    // Pause all input besides escape
    public bool pauseInput = false;

    //additional scripts
    [Header("New input system")]
    private PlayerArms playerarms;
    public GameObject eraserObject;
    public GameObject armsObject;
    public bool isGamepad = false;
    private Vector2 aimDirection;

    [HideInInspector]
    public PlayerInput playerInput;

    // Death
    public static event Action OnPlayerDeath;
    public static event Action SelfReviveStart;
    public static event Action SelfReviveHandUp;
    public static event Action OnSelfReviveComplete;
    private bool death = false;
    private bool isSelfReviving = false;
    private float selfReviveTimer = 0f;

    Vector2 topLeft = new Vector2(-1f, 0.5f).normalized;
    Vector2 topRight = new Vector2(1f, 0.50f).normalized;
    Vector2 bottomLeft = new Vector2(-1f, -0.5f).normalized;
    Vector2 bottomRight = new Vector2(1f, -0.5f).normalized;

    //Vector2 topLeft = new Vector2(-0.5f, 1f).normalized;
    //Vector2 topRight = new Vector2(0.5f, 1f).normalized;
    //Vector2 bottomLeft = new Vector2(-0.5f, -1f).normalized;
    //Vector2 bottomRight = new Vector2(0.5f, -1f).normalized;
    Vector2 diagonalVelocity = new Vector2(0f,0f);


    // Start is called before the first frame update
    void Start()
    {
    
        playerInput = CustomInput.instance.playerInput;

        cam = Camera.main;
        noZoom = cam.orthographicSize;
        targetZoom = cam.orthographicSize;

        boxCollider = GetComponent<BoxCollider2D>();
        rbody = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        playerSFX = GetComponent<PlayerSFX>();
        weapon = GetComponentInChildren<Attack>();
        eraser = transform.GetChild(0).GetChild(0).gameObject.GetComponent<SpriteRenderer>();
        lifestealOrb = transform.GetChild(4).gameObject;
        volumeController = volumeControllerObject.GetComponent<VolumeController>();

        health = maxHealth;
        dashTimer = new CooldownTimer(dashCooldown, 0.8f);
        invincibilityTimer = new CooldownTimer(0f, invincibilityDuration);
        recallTimer = new CooldownTimer(recallCooldown, recallDuration);
        lifestealEndTimer = new CooldownTimer(0.1f, 0.532f);

        dashCooldownBar = new CooldownBarBehaviour(dashBar, dashCooldown);
        recallCooldownBar = new CooldownBarBehaviour(recallBar, recallCooldown);

        dashTimer.Connect(dashCooldownBar);
        recallTimer.Connect(recallCooldownBar);

        dashNotifier = dashBar.transform.parent.GetChild(1).GetComponent<UnityEngine.UI.Image>();
        recallNotifier = recallBar.transform.parent.GetChild(1).GetComponent<UnityEngine.UI.Image>();

        panel = GameObject.FindGameObjectWithTag("DamageFlash");
        damageScreen = panel.GetComponent<UnityEngine.UI.Image>();

        restricted = GameObject.Find("RestrictRally").GetComponent<UnityEngine.UI.Image>();

        //playerInput = GetComponent<PlayerInput>();

        playerarms = new PlayerArms(eraserObject, gameObject, armsObject, playerInput, this);


        playerInput.onControlsChanged += OnDeviceChanged; // If the object is ever disabled we must unsubscribe to this event

        incomingDamage.Set(0, 1, 0, 0, 0, maxHealth);
        healthBar.SetHealth(health, maxHealth);
       
    }

    public void OnDeviceChanged(PlayerInput pi)
    {
        //Debug.Log(pi.currentControlScheme.ToString());
        if(pi.currentControlScheme.Equals("Gamepad") )
        {
            isGamepad = true;
            Cursor.visible = false;
            //cursorTransform.gameObject.SetActive(true);
        }
        else if (pi.currentControlScheme.Equals("KBM"))
        {
            isGamepad = false;
            Cursor.visible = true;
            //cursorTransform.gameObject.SetActive(false);
        }
    }


    // MOVE SOME OF THE STUFF TO A REGULAR UPDATE FUNCTION !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
    // Update is called once per frame

    private void FixedUpdate()
    {
        if (!death)
        {
            directionalInput = playerInput.actions["Move"].ReadValue<Vector2>(); //* accelerationCoefficient.value;


            //checks for combined velocity need to create new function for controller to create uniform velocity

            if (!playerInput.currentControlScheme.Equals("Gamepad") && Mathf.Abs(directionalInput.x) > 0f && Mathf.Abs(directionalInput.y) > 0f)
            {



                if (directionalInput.x < 0f && directionalInput.y > 0f)
                {
                    diagonalVelocity = directionalInput.magnitude * topLeft;

                }

                else if (directionalInput.x > 0f && directionalInput.y > 0f)
                {
                    diagonalVelocity = directionalInput.magnitude * topRight;
                }

                else if (directionalInput.x < 0f && directionalInput.y < 0f)
                {
                    diagonalVelocity = directionalInput.magnitude * bottomLeft;
                }

                else if (directionalInput.x > 0f && directionalInput.y < 0f)
                { 
                    diagonalVelocity = directionalInput.magnitude * bottomRight;
                }


                float directionVector = Mathf.Rad2Deg * (Mathf.Atan(diagonalVelocity.x / diagonalVelocity.y));


                velocity.x = VelocityCalc(diagonalVelocity.x * accelerationCoefficient.value, velocity.x, speedModifier);
                velocity.y = VelocityCalc(diagonalVelocity.y * accelerationCoefficient.value, velocity.y, speedModifier * 0.5f); // multiply by 0.5f to get correct ratio

                accelerationNormalized = new Vector2(diagonalVelocity.x,diagonalVelocity.y).normalized;

                
            }


            else
            {

                //Calculate velocity
                velocity.x = VelocityCalc(directionalInput.x * accelerationCoefficient.value, velocity.x, speedModifier);
                velocity.y = VelocityCalc(directionalInput.y * accelerationCoefficient.value, velocity.y, speedModifier);
                accelerationNormalized = new Vector2(directionalInput.x,directionalInput.y).normalized;
            }

            
        }
            


    }


    // a - new directional input vector
    // v - existing velocity
    // modifier - speed modifier changed by upgrades

    private float VelocityCalc(float a, float v, float modifier = 1f)
    {
        //  a = Acceleration
        //  v = Velocity

        //Accelerate
        if (Mathf.Abs(a) > 0f && Mathf.Abs(v) <= maxVelocity.value * modifier)
        {
            v += a * modifier * Time.deltaTime;
            v = Mathf.Clamp(v, -maxVelocity.value * modifier, maxVelocity.value * modifier);
        }
        //Account for friction
        else if (Mathf.Abs(v) > 0f)
        {
            //Reduce our absolute velocity
            v = Mathf.Sign(v) * Mathf.Max(Mathf.Abs(v) - friction * modifier * Time.deltaTime, 0f);
        }

        //Return velocity bound by maxVelocity
        return v;
    }

    private void CheckDash()
    {


        // if dash is useable flash the dash notifier
        if (dashTimer.IsUseable() && !activatedDashNotifier)
        {
            var temp1 = dashNotifier.color;
            temp1.a = 1f;
            dashNotifier.color = temp1;
            activatedDashNotifier = true;
        }

        // if dash notifier is visible, decrease the alpha value
        if (dashNotifier.color.a > 0)
        {
            var temp = dashNotifier.color;
            temp.a -= 0.01f;
            dashNotifier.color = temp;

        }


        if (dashEnabled && dashTimer.IsUseable() && CanUseAbility() && playerInput.actions["Dash"].triggered && !pauseInput)
        {
            //StartCoroutine(FlashPlayerSprite(dashDuration));
            activatedDashNotifier = false;
            maxVelocity.baseIncrease += dashBoost;
            velocity += accelerationNormalized * dashBoost * 8f;
            animator.SetBool("dashing", true);
            pencil.enabled = false;
            dashTimer.StartTimer();
            playerSFX.PlayDashSFX();
            gameObject.layer = LayerMask.NameToLayer("Player Dodge");
        }
        else if (dashTimer.IsOnCooldown())
        {
            if (animator.GetBool("dashing"))
            {
                pencil.enabled = true;
                animator.SetBool("dashing", false);
                maxVelocity.baseIncrease -= dashBoost;
                gameObject.layer = LayerMask.NameToLayer("Player");
            }
        }
    }


    #region Update
    void Update()
    {
        if(!death)
        {

           
            aimDirection = playerInput.actions["Aim"].ReadValue<Vector2>();

            playerarms.FrameUpdate(aimDirection);
            dashTimer.Update();
            recallTimer.Update();
            invincibilityTimer.Update();
            lifestealEndTimer.Update();

            // Handles lifesteal animation
            if (weapon.lifestealTimer.IsActive() && weapon.lifestealStartTimer.IsOnCooldown() && !orb)
            {
                lifestealOrb.SetActive(true);
                lifestealOrb.GetComponent<Animator>().SetTrigger("lifestealstart");
                orb = true;
            }
            else if (weapon.lifestealTimer.IsOnCooldown() && orb)
            {
                lifestealOrb.GetComponent<Animator>().SetTrigger("lifestealend");
                lifestealEndTimer.StartTimer();
                orb = false;
            }
            else if (lifestealEndTimer.IsOnCooldown())
            {
                lifestealOrb.SetActive(false);
            }

            if (invincibilityTimer.IsActive() && hit) // Illustrates Iframes
            {
                sprite.color = new Color(255, 255, 255, 0.70f);
                eraser.color = new Color(255, 255, 255, 0.70f);
            }
            else if (invincibilityTimer.IsUseable() && hit)
            {
                sprite.color = new Color(255, 255, 255, 1f);
                eraser.color = new Color(255, 255, 255, 1f);
                hit = false;
            }

            // Disable movement if in dialogue/cutscene where we don't want movement
            if (!inFreezeDialogue() && !IsTimelineActive()) //&& pauseUi.active == false)
            {
                hud.SetActive(true);
                //Determine acceleration

                // Decrease SFX volume
                volumeController.inCutscene = false;
            }
            else
            {
                hud.SetActive(false);
                weapon.animator.SetBool("attacking", false);

                // Return SFX volume to original setting
                volumeController.inCutscene = true;
            }


           //Dash
           CheckDash();

            // Recall Ability

            // Update X over Recall UI
            if (restricted != null)
            {
                // if we have no allies show x over the icon otherwise flash the recall notifier if off cooldown
                if (weapon.GetAllies().Count == 0)
                {
                    var temp = restricted.color;
                    temp.a = 1f;
                    restricted.color = temp;
                }
                else
                {
                    var temp = restricted.color;
                    temp.a = 0f;
                    restricted.color = temp;

                    if (recallTimer.IsUseable() && !activatedRecallNotifier)
                    {
                        var temp1 = recallNotifier.color;
                        temp1.a = 1f;
                        recallNotifier.color = temp1;
                        activatedRecallNotifier = true;
                    }
                }
            }

            //reset notifier if we have allies or have pressed revive or recall
            if ((playerInput.actions["Rally"].triggered || playerInput.actions["Revive"].triggered) && weapon.GetAllies().Count > 0)
            {
                activatedRecallNotifier = false;
            }

            // if recall notifier is visible, decrease the alpha value
            if (recallNotifier.color.a > 0)
            {
                var temp = recallNotifier.color;
                temp.a -= 0.01f;
                recallNotifier.color = temp;
            }

            //If player pressed recall and they are not on cooldown and they have allies, do recall
            if (recallTimer.IsUseable() && CanUseAbility() && playerInput.actions["Rally"].triggered && weapon.GetAllies().Count > 0)
            {
                FreezeRB();
                recallTimer.StartTimer();
                pencil.enabled = false;
                playerSFX.PlayRallySFX();
                animationDone = false;
                animator.SetBool("New Bool", true);
            }

            if (cam.orthographicSize != noZoom && animationDone == true)
            {
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, noZoom, Time.deltaTime * 5f);
                targetZoom = noZoom;
            }

            //Predict new position
            Vector2 currentPos = rbody.position;
            Vector2 newPos = currentPos + velocity * Time.fixedDeltaTime;

            if (!(weapon.reviveTimer.IsActive() || recallTimer.IsActive() || inFreezeDialogue() || IsTimelineActive()))
            {
                //Move to new position
                rbody.MovePosition(newPos);
            }
            else
            {
                StopMovement();
            }

            //Animate
            ManageAnimations();
        

            if (health != previousHealth)
            {
                healthBar.SetHealth(health, maxHealth);
                previousHealth = health;
            }

            //change screen flash back to normal 
            ChangeScreenColor(false);
        }

        else if(death && isSelfReviving){
            selfReviveTimer += Time.deltaTime;


            if (selfReviveTimer > 6.5f)//animator.GetCurrentAnimatorStateInfo(0).length) 
            {
                //hud.SetActive(true);
                FillHealth();
                isSelfReviving = false;
                death = false;
                //armsObject.SetActive(true);
                //playerInput.ActivateInput();
                rbody.constraints = RigidbodyConstraints2D.None;
                rbody.constraints = RigidbodyConstraints2D.FreezeRotation;
                rbody.velocity = Vector2.zero;
                //invincibilityTimer.StartTimer();
                //StartCoroutine(FlashPlayerSprite(invincibilityDuration));
                //boxCollider.enabled = true;
                selfReviveTimer = 0;
                sprite.sortingOrder = 5;
                
                OnSelfReviveComplete?.Invoke();
            }
        }
    }
    #endregion


    private IEnumerator FlashPlayerSprite(float invincDuration)
    {
        float elapsed = 0f;

        while (elapsed < invincDuration)
        {


            elapsed += Time.deltaTime;
            //float x = Mathf.Clamp01(elapsed / invincibilityDuration);
            float x = ((Mathf.Sin(elapsed * 15f) + 3f) / 4f);
            var temp = sprite.color;
            temp.a = Mathf.Lerp(1f, 0.5f, x);
            sprite.color = temp;
            yield return null; 
        }
        var temp2 = sprite.color;
        temp2.a = 1f;
        sprite.color = temp2;
    }

    private void FillHealth()
    {
        health = maxHealth;
        healthBar.SetHealth(health, maxHealth);
    }
    

    private void ManageAnimations()
    {
        if (weapon.reviveTimer.IsActive() || recallTimer.IsActive() || inFreezeDialogue())
        {
            animator.SetFloat("speed", 0f);
        }
        else
        {
            animator.SetFloat("speed", velocity.magnitude);
        }

        if (!inFreezeDialogue() && !IsTimelineActive() && !weapon.reviveTimer.IsActive() && !recallTimer.IsActive())
        {
            if (dashTimer.IsActive() && velocity.x != 0f)
            {
                //Flip the sprite according to movement
                sprite.flipX = velocity.x < 0f;
            }
            else
            {
                //Flip the sprite according to mouse position relative to the players position

                if (isGamepad)
                {
                    sprite.flipX = armsObject.transform.localScale.x < 0;

                }
                else
                {
                    Vector3 mousePosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    sprite.flipX = mousePosition.x < transform.position.x;
                }
            }
        }

        //Account for backwards movement
        animator.SetBool("backwards", velocity.x != 0f && (velocity.x < 0f != sprite.flipX));

        // Check low health which triggers health bar to rotate back and forth
        CheckLowHealth();

    }

    public void StopMovement()
    {
        velocity = Vector2.zero;
        acceleration = Vector2.zero;
    }

    // Ensures movement is disabled if dialogue wants it to be
    public bool inFreezeDialogue()
    {
        if (DialogueManager.instance == null)
        {
            return false; 
        }
        else
        {
            return DialogueManager.instance.dialogueActive || Pause.PauseManager.paused;
        }
    }

    public void OodlerIncomingDamage(float damageTaken, Vector2 knockbackDir = default(Vector2), float knockbackPower = 0f)
    {
        if (dashTimer.IsActive() || inFreezeDialogue() || IsTimelineActive())
        {
            return;
        }

        HealthBarReference.SetTrigger("HealthBarShake");
        CameraReference.SetTrigger("Shake");

        Debug.Log(health);
        health = health - damageTaken; 
         if(AchievementManager.instance!=null){
            AchievementManager.instance.stats.TakenDamage();
        }
        
        invincibilityTimer.StartTimer();
        healthBar.SetHealth(health, maxHealth);
        
        hit = true;

        //Apply Knockback
        if (knockbackPower > 0f)
        {
            velocity = knockbackDir.normalized * knockbackPower * 3;
        }

        // function will make the health bar move around when low on health


        // flashes damage indicator around health bar
        ChangeScreenColor(true);

        if (health <= 0f && !isSelfReviving && !death)
        {
            if(AchievementManager.instance!=null){
                Debug.Log("achievment manager not null");
                AchievementManager.instance.stats.IncrementDeaths();
            }
          
            death = true;
            animator.SetBool("isDead", true);
            armsObject.SetActive(false);
            playerInput.DeactivateInput();
            rbody.velocity = new Vector2(0f, 0f);
            rbody.constraints = RigidbodyConstraints2D.FreezeAll;
            boxCollider.enabled = false;
            sprite.sortingOrder = 200;
            hud.SetActive(false);
            OnPlayerDeath?.Invoke();
        }
    }

    public void FreezeRB()
    {
        
        rbody.constraints = RigidbodyConstraints2D.FreezeAll;
        rbody.velocity = Vector2.zero;
    }

    public void UnFreezeRB()
    {
        rbody.constraints = RigidbodyConstraints2D.None;
        rbody.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    // Function to run when player takes damage
    public void Damage(float damageTaken, Vector2 knockbackDir = default(Vector2), float knockbackPower = 0f)
    {
        if (!death)
        {
            if (dashTimer.IsActive() || inFreezeDialogue() || IsTimelineActive())
            {
                return;
            }

            HealthBarReference.SetTrigger("HealthBarShake");
            CameraReference.SetTrigger("Shake");

            if (UsingAbility())
            {
                health -= incomingDamage.Calculate(damageTaken * (1 - abilityDamageReduction));
            }
            else
            {
                health -= incomingDamage.Calculate(damageTaken);
            }
            if(AchievementManager.instance!=null){
                AchievementManager.instance.stats.TakenDamage();
            }
            invincibilityTimer.StartTimer();
            StartCoroutine(FlashPlayerSprite(invincibilityDuration));
            healthBar.SetHealth(health, maxHealth);
            hit = true;

            //Apply Knockback
            if (knockbackPower > 0f)
            {
                velocity = knockbackDir.normalized * knockbackPower * 3;
            }

            // function will make the health bar move around when low on health


            // flashes damage indicator around health bar
            ChangeScreenColor(true);

            // Death Animation
            if (health <= 0f && !isSelfReviving && !death)
            {
                 if(AchievementManager.instance!=null){
                    Debug.Log("achievment manager not null");
                    AchievementManager.instance.stats.IncrementDeaths();
                }
                death = true;
                animator.SetBool("isDead", true);
                armsObject.SetActive(false);
                playerInput.DeactivateInput();
                rbody.velocity = new Vector2(0f, 0f);
                rbody.constraints = RigidbodyConstraints2D.FreezeAll;
                boxCollider.enabled = false;
                sprite.sortingOrder = 200;
                hud.SetActive(false);
                OnPlayerDeath?.Invoke();
            }
        }
    }

    // 
    public void HandUp()
    {
        Debug.Log("HandUp animation event fired");
        SelfReviveHandUp?.Invoke();
    }


    public void StartSelfRevive()
    {
        isSelfReviving = true;
        selfReviveTimer = 0f;
        animator.SetBool("isDead", false);
        animator.SetTrigger("selfRevive");
        SelfReviveStart?.Invoke();
    }

    // function to handle changing the color of the screen when damaged
    public void ChangeScreenColor(bool damaged)
    {
        if (damageScreen != null)
        {
            if (damageScreen.color.a > 0 && !damaged)
            {
                var temp = damageScreen.color;
                temp.a -= 0.005f;
                damageScreen.color = temp;

            }
            // change screen to red by adjusting alpha value
            if (damaged)
            {
                var temp = damageScreen.color;
                temp.a = 0.5f;
                damageScreen.color = temp;
            }
        }
    }

    public void CheckLowHealth()
    {
        if (health < maxHealth/3f)
        {
            HealthBarReference.SetBool("LowHealth", true);
        }
        else
        {
            HealthBarReference.SetBool("LowHealth", false);
        }
    }

    // Function to run when player heals
    public void Heal(float healthRestored)
    {
        if (!canHeal)
            return;

        if (health < maxHealth)
        {
            health += healthRestored;
        }
        else
        {
            health = maxHealth;
        }
        healthBar.SetHealth(health, maxHealth);
    }
 
    //Some abilities can not be used simultaneously - Check to see if any of those are not active
    public bool CanUseAbility()
    {
        //Debug.Log(dashTimer.IsActive());
        return !(weapon.reviveTimer.IsActive() || dashTimer.IsActive() || recallTimer.IsActive()) &&
               !(inFreezeDialogue() || IsTimelineActive());
    }

    public bool UsingAbility()
    {
        return weapon.reviveTimer.IsActive() || recallTimer.IsActive() || weapon.lifestealTimer.IsActive() || dashTimer.IsActive() || weapon.lifestealStartTimer.IsActive();
    }

    //Animate the camera zoom
    public void ZoomCamera(float zoom)
    {
      float targetSize = cam.orthographicSize * (1f - zoom);
      cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, Time.deltaTime * 0.4f);
    }

    // Teleport function which is called as an animation event in g'liches recall animation
    public void teleport()
    {
        
        animator.SetBool("New Bool", false);
        animationDone = true;
        pencil.enabled = true;
        enemies = null;
        enemies = GameObject.FindGameObjectsWithTag("Enemy");
        
        var Safespot = findOpenSpace();
        Vector3 teleportRadius = new Vector3(3f, 3f, 0f);
        Vector3 total = Vector3.Scale(Safespot.Item1, teleportRadius);

        foreach ( GameObject enemy in enemies) {
            EnemyAI enemyai = enemy.GetComponent<EnemyAI>();
            if (enemyai != null)
            {
                if (enemyai.team == Team.player)
                {
                    enemy.transform.position = transform.position + total;

                    StatusEffectController effectController = enemy.GetComponent<StatusEffectController>();
                    if (effectController != null && rallyEffect != null)
                    {
                        effectController.AddStatusEffect(rallyEffect);
                    }
                }
            }
        }
        UnFreezeRB();
    }

    // This function will find a direction to teleport allies into that is not next to a wall
    // returns a vector3 with the viable direction and a float with the distance of a ray in that direction
    public (Vector3, float) findOpenSpace()
    {


        // offset used to make sure that the players position is not overlapping with wall
        var directions = new List<Vector3> { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.left + Vector3.down, Vector3.right + Vector3.up, Vector3.left + Vector3.up, Vector3.right + Vector3.down };
        Vector3 offSet = new Vector3(0f, -4f, 0f);
        Vector3 PlayerPosition = transform.position + offSet;
        int layerMask = 1 << 8;
        float best_distance = 0;
        Vector3 bestDirection = Vector3.zero;
        Vector2 point = new Vector2(0,0);


        // This for loop will go through all directions and teleport the enemies in the direction where there is the most available space
        foreach (Vector3 direction in directions)
        {
            RaycastHit2D hit = Physics2D.Raycast(PlayerPosition, direction, Mathf.Infinity, layerMask);
            //Debug.DrawRay(PlayerPosition, (Vector3.up) * 100f, Color.red, 5f);
            
            if (hit)
            {
                float distance = hit.distance;
               
                if (distance > best_distance)
                {
                    point = hit.point;
                    best_distance = distance;
                    bestDirection = direction;
                    
                }
            }
        }
        var bestDirDis = (bestDirection, best_distance);
        return bestDirDis;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {   
        return;
    }

    public void SetTimelineActive(bool isActive)
    {
        timelinePlaying = isActive;
        if (isActive)
        {
              DialogueManager.instance.Paused();
        }
        else
        {
            DialogueManager.instance.Unpaused();
        }
    }

    public bool IsTimelineActive()
    {
        return timelinePlaying;
    }

    //Save Game Stuff
    public void LoadData(GameData data)
    {
        /*
        if (data.skipCutscene)
        {
            transform.position = data.playerPosition;
        }*/
    }

    public void SaveData(ref GameData data)
    {
        data.playerPosition = transform.position;
    }

    public Vector2 GetVelocity()
    {
        return velocity;
    }

    // function that pauses player input
    
    public bool isDead()
    {
        return death;
    }

    public bool IsSelfReviving()
    {
        return isSelfReviving;
    }
    public PlayerInput getInputSystem()
    {
        return playerInput;
    }

     public void ChangeSpriteSortingOrder(int sortingLayer){
        sprite.sortingOrder = sortingLayer;
    }

    public SpriteRenderer GetPencil()
    {
        return pencil;
    }

    public void DisableInput()
    {
        playerInput.actions.FindAction("Move").Disable();
        playerInput.actions.FindAction("Dash").Disable();
        playerInput.actions.FindAction("LifeSteal").Disable();
        playerInput.actions.FindAction("Revive").Disable();
        playerInput.actions.FindAction("Rally").Disable();
        playerInput.actions.FindAction("Attack").Disable();
        playerInput.actions.FindAction("Aim").Disable();

    }

    public void EnableInput()
    {
        playerInput.ActivateInput();
    }

  
}
