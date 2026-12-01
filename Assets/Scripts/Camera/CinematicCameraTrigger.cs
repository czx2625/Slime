using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SlimePuzzle.Player;

public class CinematicCameraTrigger : MonoBehaviour
{
    [Header("摄像机设置")]
    public Camera mainCamera;
    public Camera targetCamera;
    public Transform targetObject;
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("运镜参数")]
    public float duration = 3f;
    public float moveSpeed = 5f;

    [Header("角色控制")]
    public GameObject character;

    [Header("触发设置")]
    public bool useTrigger = true;

    private bool isTransitioning = false;
    private bool hasTriggered = false;
    private Vector3 originalCamPos;
    private Quaternion originalCamRot;
    private bool isCharacterFrozen = false;

    private List<MonoBehaviour> characterScripts = new List<MonoBehaviour>();
    private Rigidbody2D characterRb;
    private Animator characterAnimator; 

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;

        if (mainCamera != null)
        {
            originalCamPos = mainCamera.transform.position;
            originalCamRot = mainCamera.transform.rotation;
        }

        if (targetCamera != null) targetCamera.enabled = false;
        if (mainCamera != null) mainCamera.enabled = true;

        // 初始化时，获取玩家身上的组件
        if (character != null)
        {
            characterScripts.AddRange(character.GetComponentsInChildren<MonoBehaviour>());
            characterRb = character.GetComponent<Rigidbody2D>();
            characterAnimator = character.GetComponentInChildren<Animator>(); 
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!useTrigger || isTransitioning || hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            StartCameraTransition();
        }
    }

    public void StartCameraTransition()
    {
        if (isTransitioning || hasTriggered) return;
        if (mainCamera == null || targetCamera == null || targetObject == null) return;

        hasTriggered = true;
        StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        isTransitioning = true;

        FreezeCharacter(true);

        var followScript = mainCamera.GetComponent<CameraFollow>();
        if (followScript != null) followScript.enabled = false;

        mainCamera.enabled = false;
        targetCamera.enabled = true;

        Transform targetCamTrans = targetCamera.transform;
        targetCamTrans.position = originalCamPos;
        targetCamTrans.rotation = originalCamRot;

        float elapsedTime = 0f;
        Vector3 targetPos = targetObject.position + offset;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            targetCamTrans.position = Vector3.MoveTowards(targetCamTrans.position, targetPos, moveSpeed * Time.deltaTime);
            yield return null;
        }

        targetCamTrans.position = targetPos;

        targetCamera.enabled = false;
        mainCamera.enabled = true;

        mainCamera.transform.position = originalCamPos;
        mainCamera.transform.rotation = originalCamRot;

        if (followScript != null) followScript.enabled = true;

        FreezeCharacter(false);
        isTransitioning = false;
    }

    private void FreezeCharacter(bool freeze)
    {
        if (isCharacterFrozen == freeze) return;
        isCharacterFrozen = freeze;

        if (character != null)
        {
            // 禁用玩家身上的所有控制脚本（不再接受输入）
            foreach (var script in characterScripts)
            {
                if (script != this && script != null)
                {
                    script.enabled = !freeze;
                }
            }

            if (characterAnimator != null)
            {
                characterAnimator.enabled = !freeze;
            }

            if (characterRb != null)
            {
                if (freeze)
                {
                    characterRb.velocity = Vector2.zero;
                    characterRb.simulated = false;
                }
                else
                {
                    characterRb.simulated = true;
                }
            }
        }
    }
}