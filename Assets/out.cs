
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class SceneTransition : MonoBehaviour
{
    [Header("Settings")]
    public float fadeDuration = 1f;
    public float blackScreenWait = 0.2f;

    [Header("Trigger")]
    public string playerTag = "Player";

    private static SceneTransition instance;

    private Canvas canvas;
    private Image fadeImage;

    private bool transitioning;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);

        CreateCanvas();
    }

    private void Start()
    {
        StartCoroutine(FadeIn());
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Fade Canvas");

        canvasObject.transform.SetParent(transform);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        canvasObject.AddComponent<CanvasScaler>();

        GameObject imageObject = new GameObject("Black Screen");

        imageObject.transform.SetParent(canvasObject.transform, false);

        fadeImage = imageObject.AddComponent<Image>();

        fadeImage.color = Color.black;
        fadeImage.raycastTarget = true;

        RectTransform rect = fadeImage.rectTransform;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        SetAlpha(1f);
    }

    private void SetAlpha(float alpha)
    {
        if (fadeImage == null)
            return;

        Color color = Color.black;
        color.a = alpha;

        fadeImage.color = color;
    }

    private IEnumerator Fade(float from, float to)
    {
        float timer = 0f;

        SetAlpha(from);

        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(timer / fadeDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            SetAlpha(Mathf.Lerp(from, to, t));

            yield return null;
        }

        SetAlpha(to);
    }

    private IEnumerator FadeIn()
    {
        yield return Fade(1f, 0f);
    }

    private IEnumerator ReloadScene()
    {
        transitioning = true;

        // Fade to completely black.
        yield return Fade(0f, 1f);

        // Wait while black.
        yield return new WaitForSecondsRealtime(blackScreenWait);

        // Remember the exact active scene.
        Scene currentScene = SceneManager.GetActiveScene();
        string scenePath = currentScene.path;

        Debug.Log("Reloading scene: " + currentScene.name);

        // Reload only after the fade is complete.
        AsyncOperation operation;

        if (!string.IsNullOrEmpty(scenePath))
        {
            operation = SceneManager.LoadSceneAsync(scenePath);
        }
        else
        {
            operation = SceneManager.LoadSceneAsync(
                currentScene.buildIndex
            );
        }

        if (operation == null)
        {
            Debug.LogError("Scene loading failed!");
            transitioning = false;
            yield break;
        }

        while (!operation.isDone)
            yield return null;

        // Keep screen black until the scene is loaded.
        yield return null;

        // Fade into the reloaded scene.
        yield return Fade(1f, 0f);

        transitioning = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (transitioning)
            return;

        StartCoroutine(ReloadScene());
    }
}
