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
            StartCoroutine(SongCrossfade(currentScene));
        }

        if(!isCrossfading && mainAudio.time + 2 >= mainAudio.clip.length)
        {
            Debug.Log("Shuffled");
            StartCoroutine(SongCrossfade(currentScene, true));
        }

        currentMusic = mainAudio.clip.name;
    }

    IEnumerator SongCrossfade(string nextScene = "Menu", bool fromStart = false)
    {
        if (isCrossfading)
        {
            yield break;
        }
            

        isCrossfading = true;

        stagingAudio.clip = nextScene switch
        {
            "Settings" => settingMusic[Random.Range(0, settingMusic.Count)],
            "Stage" => gameplayMusic[Random.Range(0, gameplayMusic.Count)],
            _ => menuMusic[Random.Range(0, menuMusic.Count)]
        };

        StartCoroutine(AudioFade.FadeIn(stagingAudio, 2f, mainAudio.time >= stagingAudio.clip.length || fromStart ? 0 : mainAudio.time));
        yield return StartCoroutine(AudioFade.FadeOut(mainAudio, 2f));
        
        mainAudio.clip = stagingAudio.clip;
        mainAudio.time = stagingAudio.time;
        mainAudio.volume = 1;
        
        mainAudio.Play();
        
        isCrossfading = false;
    }
}
