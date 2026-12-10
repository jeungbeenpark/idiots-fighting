using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class AudioFade
{
    public static IEnumerator FadeIn (AudioSource audioSource, float FadeTime, float timeOffset = 0, float endVolume = 1) {
        audioSource.time = timeOffset;
        audioSource.volume = 0;
        
        audioSource.Play();

        while (audioSource.volume < endVolume) {
            audioSource.volume += Time.deltaTime / FadeTime;

            yield return null;
        }

        audioSource.volume = 0;
    }

    public static IEnumerator FadeOut (AudioSource audioSource, float FadeTime) {
        float startVolume = audioSource.volume;

        while (audioSource.volume > 0) {
            audioSource.volume -= startVolume * Time.deltaTime / FadeTime;

            yield return null;
        }

        audioSource.Stop();
    }
}
