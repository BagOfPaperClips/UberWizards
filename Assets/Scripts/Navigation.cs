using UnityEngine;
using UnityEngine.UI;

public class Navigation : MonoBehaviour
{
    [SerializeField] CameraFollow cameraFollow;  

    [SerializeField] Image l1;
    [SerializeField] Image l2;
    [SerializeField] Image l3;
    [SerializeField] Image l4;

    [SerializeField] Image b;

    [SerializeField] Image r1;
    [SerializeField] Image r2;
    [SerializeField] Image r3;
    [SerializeField] Image r4;

    [SerializeField] GameObject w1;
    [SerializeField] GameObject w2;
    [SerializeField] GameObject winScreen;

    int lastScreen = -1;

    void Start()
    {
        winScreen.SetActive(false);
    }

    void Update()
    {
        int screen = cameraFollow.CurrentScreen;
        if (screen == lastScreen) return;   // only change when screen changes
        lastScreen = screen;

        // Keep White
        l4.color = Color.white;
        l3.color = Color.white;
        l2.color = Color.white;
        l1.color = Color.white;
        b.color = Color.white;
        r1.color = Color.white;
        r2.color = Color.white;
        r3.color = Color.white;
        r4.color = Color.white;

        // Color depending on which screen players are on
        if (screen == 0) l4.color = Color.red;
        if (screen == 1) l3.color = Color.red;
        if (screen == 2) l2.color = Color.red;
        if (screen == 3) l1.color = Color.red;
        if (screen == 4) b.color = Color.magenta;
        if (screen == 5) r1.color = Color.blue;
        if (screen == 6) r2.color = Color.blue;
        if (screen == 7) r3.color = Color.blue;
        if (screen == 8) r4.color = Color.blue;
    }
}