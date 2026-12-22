using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DisableSourceWhenStopped : MonoBehaviour
{
    private AudioSource source;
    [SerializeField] Animator anim;
    [SerializeField] float holdSeconds = 0.1f;   // how long "done" must stay true

    int lastHash;
    float lastTime;

    void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        StartCoroutine(WaitAndDeactivate());
    }

    IEnumerator WaitAndDeactivate()
    {
        yield return null;

        lastHash = 0;
        lastTime = 0f;
        float doneFor = 0f;

        while (doneFor < holdSeconds)
        {
            // AnimationDone() must run every frame (no && short-circuit) so the tracking stays current
            bool animDone = AnimationDone();
            bool done = animDone && !source.isPlaying;

            doneFor = done ? doneFor + Time.deltaTime : 0f;
            yield return null;
        }

        gameObject.SetActive(false);
    }

    bool AnimationDone()
    {
        if (anim == null) return true;

        AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);

        // different state, or the same state that jumped back toward 0 -> it restarted
        bool restarted = info.shortNameHash != lastHash || info.normalizedTime < lastTime;
        lastHash = info.shortNameHash;
        lastTime = info.normalizedTime;

        if (restarted || anim.IsInTransition(0)) return false;

        return info.normalizedTime >= 1f;
    }
}