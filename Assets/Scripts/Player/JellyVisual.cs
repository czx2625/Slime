using System.Collections;
using UnityEngine;

public class JellyVisual : MonoBehaviour
{
    private Vector3 originalScale;
    private Coroutine jellyCoroutine;

    private void Awake()
    {
        // 记录你面板上原本调好的图片大小
        originalScale = transform.localScale;
    }

    /// <summary>
    /// 触发果冻压扁/拉伸效果
    /// </summary>
    /// <param name="xScale">X轴倍率</param>
    /// <param name="yScale">Y轴倍率</param>
    /// <param name="duration">恢复所需时间</param>
    public void PlayJelly(float xScale, float yScale, float duration = 0.3f)
    {
        if (jellyCoroutine != null) StopCoroutine(jellyCoroutine);
        jellyCoroutine = StartCoroutine(JellyRoutine(xScale, yScale, duration));
    }

    private IEnumerator JellyRoutine(float xScale, float yScale, float duration)
    {
        Vector3 targetScale = new Vector3(originalScale.x * xScale, originalScale.y * yScale, originalScale.z);

        // 1. 瞬间变形（挤压或拉伸）
        transform.localScale = targetScale;

        // 2. 像弹簧一样平滑恢复（使用 Mathf.Sin 或者弹性插值）
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            // 使用 SmoothStep 让恢复过程非常丝滑，类似果冻
            float progress = timer / duration;
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            transform.localScale = Vector3.Lerp(targetScale, originalScale, smoothProgress);
            yield return null;
        }

        transform.localScale = originalScale;
        jellyCoroutine = null;
    }
}