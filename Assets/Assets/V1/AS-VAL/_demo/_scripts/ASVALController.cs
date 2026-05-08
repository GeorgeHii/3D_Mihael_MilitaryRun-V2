using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ASVALController : MonoBehaviour {
	
	public Animator ASVALAnimator;
	
	public int foregripState = 0;
	private bool isSuppressed = true;
	private bool isEquipped = true;
	public bool inAction = true;
	private bool hasInitialised = false;
	
	
    
    void Start() {
        
		Cursor.visible = false;
		Screen.lockCursor = true;
		
		StartCoroutine(initialiseWeapon());
		
    }

    
    void Update() {
        
		// Weapon is equipped and active as intended.
		if (isEquipped && ASVALAnimator.gameObject.activeSelf == true) {
			
			
			// One-off actions
			
			if (Input.GetKeyDown(KeyCode.Q) && !inAction) {
				inAction = true;
				StartCoroutine(holsterWeapon());
			}  
			
			// Common actions
			
			if (Input.GetMouseButtonDown(0) && !inAction) {
				inAction = true;
				StartCoroutine(fireWeapon());
			} else if (Input.GetKeyDown(KeyCode.R) && !inAction) {
				inAction = true;
				StartCoroutine(reloadWeapon());
			/** WE RECOMMEND REMOVING THIS IF-BLOCK IN PRODUCTION **/
			} else if (Input.GetKeyDown(KeyCode.T) && !inAction) {
				inAction = true;
				StartCoroutine(reloadWeaponEmpty());
			}
			/** ^ REMOVE THIS IF-BLOCK, AND INSTEAD HANDLE AMMO COUNT TO RUN THIS "RELOAD EMPTY" ANIMATION ^ **/
			
		// Weapon is set as equipped but NOT active as intended.
		} else if (isEquipped && ASVALAnimator.gameObject.activeSelf == false) {
			
			ASVALAnimator.gameObject.SetActive(true);
			
			if (hasInitialised) {
				ASVALAnimator.SetBool("hasInitialised", true);
			}
			
		// Weapon is unequipped.
		} else if (!isEquipped) {
			
			if (Input.GetKeyDown(KeyCode.Q)) {
				isEquipped = true;
			}
			
		}
		
    }
	
	IEnumerator initialiseWeapon () {
		
		yield return new WaitForSeconds(1.1f);
		ASVALAnimator.SetBool("hasInitialised", true);
		hasInitialised = true;
		inAction = false;

    }
	
	IEnumerator fireWeapon () {
		
		ASVALAnimator.SetTrigger("Fire");
		yield return new WaitForSeconds(0.1f);
		inAction = false;

    }
	
	IEnumerator reloadWeapon () {
		
		ASVALAnimator.SetTrigger("Reload");
		yield return new WaitForSeconds(2.9f);
		inAction = false;

    }
	
	IEnumerator reloadWeaponEmpty () {
		
		ASVALAnimator.SetTrigger("ReloadSlow");
		yield return new WaitForSeconds(4.3f);
		inAction = false;

    }
	
	IEnumerator holsterWeapon () {
		
		ASVALAnimator.SetTrigger("Hide");
		yield return new WaitForSeconds(0.37f);
		isEquipped = false;
		ASVALAnimator.gameObject.SetActive(false);
		inAction = false;

    }
	
}
