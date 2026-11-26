using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExtensionController : MonoBehaviour
{
    public ExtensionEmptyMoveTrigger movementTriggers;
    private bool hasFoundMovementTriggers = false;

    private void Start() {
        FindMovementTriggers();
    }

    private void Update() {
        if (!hasFoundMovementTriggers) {
            FindMovementTriggers();
        }

        if (Input.GetKeyDown(KeyCode.Space) && movementTriggers != null && !movementTriggers.IsWaitingForAudio()) {
            movementTriggers.MoveToNextPosition();
            Debug.Log("SpacePressed");
        }
    }

    private void FindMovementTriggers() {
        GameObject playerObject = GameObject.Find("XR Origin (XR Rig) Controller");

        if (playerObject != null) {
            movementTriggers = playerObject.GetComponentInChildren<ExtensionEmptyMoveTrigger>();
        }

        if (movementTriggers != null) {
            hasFoundMovementTriggers = true;
            Debug.Log("SpacebarInputHandler: Successfully found MovementTriggers!");
        }
    }
}
