using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicClass : MonoBehaviour
{
    public static string currentMusic;

    public AudioSource mainAudio;
    public AudioSource stagingAudio;

    public List<AudioClip> menuMusic;
    public List<AudioClip> gameplayMusic;
    public List<AudioClip> settingMusic;

    string currentScene = "Menu", currentSceneSaved = "Menu";

    void Start()
    {
        mainAudio.clip = menuMusic[Random.Range(0, menuMusic.Count)];
        mainAudio.Play();
    }

    bool isCrossfading = false;

    void Update()
    {
        currentScene = SceneManager.GetSceneAt(SceneManager.loadedSceneCount - 1).name == "Init" ? "Menu" : SceneManager.GetSceneAt(SceneManager.loadedSceneCount - 1).name;

        if(currentSceneSaved != currentScene)
        {
            currentSceneSaved = currentScene;
            StartCrossfade(currentScene);
        }

        if(!isCrossfading && mainAudio.time + 2 >= mainAudio.clip.length)
        {
            Debug.Log("Shuffled");
            StartCrossfade(currentScene, true);
        }

        currentMusic = mainAudio.clip.name;
    }

    private Coroutine crossfade;
    private Coroutine currentFade;
    private Coroutine lastFade;

    void StartCrossfade(string nextScene, bool fromStart = false)
    {
        if (isCrossfading)
        {
            StopCoroutine(crossfade);
            if (currentFade != null) StopCoroutine(currentFade);
            if (lastFade != null) StopCoroutine(lastFade);

            mainAudio.clip = stagingAudio.clip;
            mainAudio.time = stagingAudio.time;
            mainAudio.volume = stagingAudio.volume;
            mainAudio.Play();
            stagingAudio.Stop();

            isCrossfading = false;
        }

        crossfade = StartCoroutine(SongCrossfade(nextScene, fromStart));
    }

    IEnumerator SongCrossfade(string nextScene = "Menu", bool fromStart = false)
    {
        isCrossfading = true;

        stagingAudio.clip = nextScene switch
        {
            "Settings" => settingMusic[Random.Range(0, settingMusic.Count)],
            "Lobby" => settingMusic[Random.Range(0, settingMusic.Count)],
            "Stage" => gameplayMusic[Random.Range(0, gameplayMusic.Count)],
            _ => menuMusic[Random.Range(0, menuMusic.Count)]
        };

        currentFade = StartCoroutine(AudioFade.FadeIn(stagingAudio, 2f, mainAudio.time >= stagingAudio.clip.length || fromStart ? 0 : mainAudio.time));
        yield return lastFade = StartCoroutine(AudioFade.FadeOut(mainAudio, 2f));

        mainAudio.clip = stagingAudio.clip;
        mainAudio.time = stagingAudio.time;
        mainAudio.volume = 1;

        mainAudio.Play();

        isCrossfading = false;
    }
}