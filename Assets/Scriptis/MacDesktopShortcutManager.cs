using UnityEngine;

public class MacDesktopShortcutManager : MonoBehaviour
{
    private static MacDesktopShortcutManager instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (instance != null)
        {
            return;
        }

        new GameObject(nameof(MacDesktopShortcutManager))
            .AddComponent<MacDesktopShortcutManager>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        bool commandPressed =
            Input.GetKey(KeyCode.LeftCommand) ||
            Input.GetKey(KeyCode.RightCommand) ||
            Input.GetKey(KeyCode.LeftControl) ||
            Input.GetKey(KeyCode.RightControl);

        if (commandPressed && Input.GetKeyDown(KeyCode.Q))
        {
            Application.Quit();
        }

        if (commandPressed && Input.GetKeyDown(KeyCode.F))
        {
            Screen.fullScreen = !Screen.fullScreen;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && Screen.fullScreen)
        {
            Screen.fullScreen = false;
        }
    }
}
