using UnityEngine;

public class HitStopManager : MonoBehaviour
{
    public static HitStopManager Instance { get; private set; }

    private float hitStopTimer;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (hitStopTimer <= 0) return;

        hitStopTimer = hitStopTimer - Time.unscaledDeltaTime;
        if (hitStopTimer <= 0)
        {
            Time.timeScale = 1f;
        }
    }

    public static void Trigger(float duration, float timeScale)
    {
        if (Instance == null) return;

        Instance.hitStopTimer = duration;
        Time.timeScale = timeScale;
    }
}
