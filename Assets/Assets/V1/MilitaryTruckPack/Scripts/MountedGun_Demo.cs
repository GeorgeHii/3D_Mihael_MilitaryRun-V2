using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MountedGun_Demo : MonoBehaviour {

    [Header("For Demo Only")]
    public bool FireWeapon;                       //If true, the weapon will fire
    public Transform Target;                //The weapon will aim at this
    [Space(20f)]


    [Header("Weapon Functionality")]
    public GameObject MainGunRoot;          //Vertical rotation root element
    public Vector2 VerticalAngleLimit;      //Limits weapons's vertical elevation
    public float RotationSpeed = 10f;       //Weapons's rotation speed
    public float RateOfFire;			    //Rate of fire
    public int GunBarrels = 2;              //Number of barrels
    public List<FrameAnimator> MuzzleFlash; //Muzle Flash entities -- must be one for each barrel
    
    private float cooldownLeft = 0;         //Defines how long is left until the next shot is possible (i.e if >0 it will not fire) - should be updated as time passes
    private Animator animator;              //Stores the Animator component
    private int curGun = 1;                 //The current selected barrel (which will fire)

    // Use this for initialization
    void Start () {
        animator = GetComponent<Animator>();
    }
	
	// Update is called once per frame
	void Update () {
        //These are meant for Demo functionality
        //Should be replaced with proper calls to the Fire() and setTargetEased() as required by your project.
        if (FireWeapon) Fire();
        if (Target != null) setTargetEased(Target.position);
	}


    void FixedUpdate()
    {
        //Cooldown management
        if (cooldownLeft > 0f)
        {
            cooldownLeft -= Time.fixedDeltaTime;//Time.deltaTime;
        }

        if (cooldownLeft < 0f)
        {
            cooldownLeft = 0f;
        }
    }


    /// <summary>
    /// Aims the weapon at the given position and applies the maximum speed
    /// </summary>
    public void setTargetEased(Vector3 TargetPosition)
    {
        Vector3 turretRot = TargetPosition - MainGunRoot.transform.position;
        turretRot.y = 0f;
        transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.LookRotation(turretRot), RotationSpeed * Time.deltaTime);

        Vector3 mainGunRot = Vector3.Normalize(TargetPosition - MainGunRoot.transform.position);
        float xRot = Mathf.Rad2Deg * Mathf.Acos(Vector3.Dot(mainGunRot, Vector3.up)) - 90f;
        xRot = Mathf.Clamp(xRot, VerticalAngleLimit.x, VerticalAngleLimit.y);
        mainGunRot = new Vector3(xRot, 0f, 0f);

        MainGunRoot.transform.localRotation = Quaternion.Lerp(MainGunRoot.transform.localRotation, Quaternion.Euler(mainGunRot), RotationSpeed * Time.deltaTime);
    }


    /// <summary>
    /// Main firing function -- Will only trigger if cooldownLeft is 0
    /// </summary>
    public void Fire()
    {
        //Cooldown Between Shots
        if (cooldownLeft > 0f)
        {
            return;
        }
        cooldownLeft = 60f / RateOfFire;

        //Selecting which barrel will fire
        curGun += 1;
        if (curGun > GunBarrels)
        {
            curGun -= GunBarrels;
        }
        
        //Animation Manger
        animator.SetTrigger("Gun" + curGun);

        //Muzzle Flash
        MuzzleFlash[curGun - 1].Fire();
        

    }
}
