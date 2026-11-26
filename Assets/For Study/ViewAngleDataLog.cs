using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System;

public class ViewAngleDataLog : MonoBehaviour
{
    public Transform leader;
    public Transform follower;
    public Transform observer;
    
    [SerializeField] private Transform leaderHead;
    [SerializeField] private Transform followerHead;
    [SerializeField] private Transform observerHead;

    private Transform stageController; // Cache the Stage Controller to save performance

    private string filePath;
    private string folderName = "System_Movement_Tracking_Data";

    void Start()
    {
        // Create the folder if it doesn't exist
        string folderPath = Path.Combine(Application.persistentDataPath, folderName);  
        if (!Directory.Exists(folderPath))  
        {  
            Directory.CreateDirectory(folderPath);  
        }  

        // Generate a unique file name based on timestamp
        string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff");  
        string fileName = $"ViewAngleData_{timestamp}.csv";  

        filePath = Path.Combine(folderPath, fileName);  
        Debug.Log($"ViewAngleData File path set to: {filePath}"); 

        // Create the CSV file and write the header (7 core variables + Frame + Time)
        string header = "Frame, Time, FviewL, FviewO, LviewF, LviewO, OviewF, OviewL, Stage\n";
        File.WriteAllText(filePath, header);    
    }

    void FixedUpdate()
    {
        if (leader != null && follower != null && observer != null)
        {
            // Calculate the 6 view angles
            float fViewL = CalculateViewAngle(followerHead, leaderHead, observerHead);
            float fViewO = CalculateViewAngle(followerHead, observerHead, leaderHead);
            
            float lViewF = CalculateViewAngle(leaderHead, followerHead, observerHead);
            float lViewO = CalculateViewAngle(leaderHead, observerHead, followerHead);
            
            float oViewF = CalculateViewAngle(observerHead, followerHead, leaderHead);
            float oViewL = CalculateViewAngle(observerHead, leaderHead, followerHead);

            // Get Stage (X coordinate of Extension VR Player Transparent Controller(Clone))
            float stageX = 0f;
            if (stageController == null)
            {
                // Dynamically find and cache to avoid expensive performance cost of finding every frame
                GameObject stageObj = GameObject.Find("Extension VR Player Transparent Controller(Clone)");
                if (stageObj != null)
                {
                    stageController = stageObj.transform;
                }
            }
            
            if (stageController != null)
            {
                stageX = stageController.position.x;
            }

            // Record the data and append it locally
            string dataRow = $"{Time.frameCount}, {Time.time:F2}, " +
                             $"{fViewL:F2}, {fViewO:F2}, {lViewF:F2}, {lViewO:F2}, {oViewF:F2}, {oViewL:F2}, {stageX:F4}\n";
            
            File.AppendAllText(filePath, dataRow);
        }
        else
        {
            // Logic to grab Leader, Follower, Observer
            GameObject leaderObject = GameObject.FindWithTag("LeaderTag");
            GameObject followerObject = GameObject.FindWithTag("FollowerTag");
            GameObject observerObject = GameObject.FindWithTag("ObserverTag");

            if (leaderObject != null) leader = leaderObject.transform;
            else Debug.LogError("leader object not found!");

            if (followerObject != null) follower = followerObject.transform;
            else Debug.LogError("follower object not found!");

            if (observerObject != null) observer = observerObject.transform;
            else Debug.LogError("observer object not found!");

            // Assign the head Transforms
            if (leader != null) leaderHead = leader.Find("Head");
            if (follower != null) followerHead = follower.Find("Head");
            if (observer != null) observerHead = observer.Find("Head");
        }
    }

    /// <summary>
    /// Calculate the view angle and return positive when inside, negative when outside (all performed on the X,Z plane)
    /// </summary>
    /// <param name="viewer">The viewing subject (e.g., Follower's head)</param>
    /// <param name="target">The target being looked at (e.g., Leader's head)</param>
    /// <param name="reference">The third person reference (e.g., Observer's head, used to determine the inside)</param>
    /// <returns>Angle value with positive or negative sign</returns>
    private float CalculateViewAngle(Transform viewer, Transform target, Transform reference)
    {
        if (viewer == null || target == null || reference == null) return 0f;

        // 1. Project the coordinates of the three onto the X,Z plane (ignore the Y axis)
        Vector3 vPos = new Vector3(viewer.position.x, 0, viewer.position.z);
        Vector3 tPos = new Vector3(target.position.x, 0, target.position.z);
        Vector3 rPos = new Vector3(reference.position.x, 0, reference.position.z);

        // 2. Get the direction vector to the target and the reference vector
        Vector3 dirToTarget = (tPos - vPos).normalized;
        Vector3 dirToRef = (rPos - vPos).normalized;
        
        // 3. Get the view direction vector of the subject (X,Z plane)
        Vector3 viewDir = new Vector3(viewer.forward.x, 0, viewer.forward.z).normalized;

        // 4. Calculate the absolute angle (0 - 180 degrees)
        float angle = Vector3.Angle(dirToTarget, viewDir);

        // 5. Use 2D cross product to calculate inside/outside
        // Formula: A x B = A.x * B.z - A.z * B.x
        // crossRef represents the deflection direction from the "target line" to the "reference line"
        float crossRef = dirToTarget.x * dirToRef.z - dirToTarget.z * dirToRef.x;
        // crossView represents the deflection direction from the "target line" to the "view line"
        float crossView = dirToTarget.x * viewDir.z - dirToTarget.z * viewDir.x;

        // If the view deflection direction is consistent with the reference deflection direction (same sign), 
        // the view is on the inside of the line.
        // We use product >= 0 to determine if they have the same sign.
        if (crossRef * crossView >= 0) 
        {
            return angle;  // Inside, positive number
        }
        else 
        {
            return -angle; // Outside, negative number
        }
    }
}

